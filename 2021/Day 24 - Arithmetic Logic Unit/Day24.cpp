#include <assert.h>
#include <fstream>
#include <iostream>
#include <map>
#include <set>
#include <sstream>
#include <string>
#include <utility>
#include <vector>
#include "../helpers.cpp"
using namespace std;

class Variables : public map<string, int> {
public:
	Variables(set<string> variableNames) {
		// Initialise with zeros
		for (string var : variableNames) {
			(*this)[var] = 0;
		}
	}
	void print() {
		Variables vars = *this;
		for (Variables::iterator it = vars.begin(); it != vars.end(); ++it) {
			cout << it->first << "=" << it->second << " ";
		}
	}
};

class Instruction {
public:
	string function;
	string targetVariable;
	bool isConstant = true;
	int constantValue;
	string variableValue;

	Instruction(string function, vector<string> args) {
		this->function = function;
		// "inp" takes one argument; the others two
		assert((function == "inp" && args.size() == 1) ||
		       (function != "inp" && args.size() == 2));
		// First argument: variable to assign to
		this->targetVariable = args[0];
		// Second argument: optional value
		if (args.size() > 1) {
			try { // Numeric value
				this->constantValue = stoi(args[1]);
			}
			catch (const invalid_argument& e) { // String: variable
				this->variableValue = args[1];
				this->isConstant = false;
			}
		}
	}

	void evaluate(Variables& vars, int inputValue = 0) {
		int value = this->isConstant ? this->constantValue
		          : vars[this->variableValue];

		if (this->function == "inp") { // Assign digit from input
			vars[this->targetVariable] = inputValue;
		}
		else if (this->function == "add") { // Addition
			vars[this->targetVariable] += value;
		}
		else if (this->function == "mul") { // Multiplication
			vars[this->targetVariable] *= value;
		}
		else if (this->function == "div") { // Truncated division
			vars[this->targetVariable] /= value;
		}
		else if (this->function == "mod") { // Modulo
			vars[this->targetVariable] %= value;
		}
		else if (this->function == "eql") { // Equality
			vars[this->targetVariable] = vars[this->targetVariable] == value ? 1 : 0;
		}
	}
};

// Group of instructions starting with an "inp" (and containing no others)
class InstructionGroup {
public:
	vector<Instruction> instructions;
	bool xCanBeFalse = false;
	Variables evaluate(Variables& vars, int inputDigit) {
		for (Instruction& inst : this->instructions) {
			inst.evaluate(vars, inputDigit);
		}
		return vars;
	}
	void checkIfXCanBeFalse() {
		// Run the group with all zeroes up until the first "eql"
		// to check the value of the constant in x0
		Variables vars({ "x", "z" });
		for (Instruction& inst : this->instructions) {
			if (inst.function == "eql") {
				break;
			}
			inst.evaluate(vars, 0);
		}
		this->xCanBeFalse = vars["x"] < 10;
	}
};

class Program {
public:
	vector<InstructionGroup> groups;
	set<string> variableNames;
	void addInstruction(string line) {
		// Split on spaces
		stringstream s(line);
		string word;
		// First word: instruction name
		getline(s, word, ' ');
		string func = word;
		// Remaining words: arguments
		vector<string> args;
		while (getline(s, word, ' ')) {
			args.push_back(word);
		}

		// Split instructions at digit inputs
		if (func == "inp") {
			InstructionGroup instGroup;
			this->groups.push_back(instGroup);
		}
		assert(this->groups.size() > 0); // Must start with inp
		int nGroup = this->groups.size() - 1;
		Instruction inst(func, args);
		this->groups[nGroup].instructions.push_back(inst);

		// Keep track of variable names
		this->variableNames.insert(inst.targetVariable);
		if (!inst.isConstant) {
			this->variableNames.insert(inst.variableValue);
		}
	}
	Variables evaluate(vector<int> input) {
		Variables vars(this->variableNames);

		int nGroup = 0;
		for (int digit : input) {
			assert(nGroup < this->groups.size());
			this->groups[nGroup].evaluate(vars, digit);
			nGroup++;
		}
		return vars;
	}
	void printInstructions() {
		for (int i = 0; i < this->groups.size(); i++) {
			cout << "Group " << i << ":\n";
			for (Instruction& inst : this->groups[i].instructions) {
				string value = inst.function=="inp" ? "" :
				               inst.isConstant ? to_string(inst.constantValue) : inst.variableValue;
				cout << " " << inst.function << " " << inst.targetVariable << " "
					 << value << "\n";
			}
		}
	}
};

class Model {
public:
	vector<int> digits;
	// Keep variable state after each digit, and only change
	// the last few when checking the next model number down
	vector<Variables> variableStates;
	Model(int digitCount, int digitValue, set<string> variableNames) {
		vector<int> digits(digitCount, digitValue);
		this->digits = digits;
		// Add an all-zero variable state
		Variables vars(variableNames);
		this->variableStates.push_back(vars);
	}
	Variables evaluate(Program program) {
		this->variableStates.clear();
		Variables vars(program.variableNames);
		this->variableStates.push_back(vars);

		int nGroup = 0;
		for (int digit : this->digits) {
			assert(nGroup < program.groups.size());
			program.groups[nGroup].evaluate(vars, digit);
			this->variableStates.push_back(vars);
			nGroup++;
		}

		assert(this->variableStates.size() == this->digits.size() + 1);
		return vars;
	}
	Variables evaluateDigit(Program program, int index) {
		assert(index < program.groups.size());
		assert(index < this->variableStates.size());
		Variables vars = this->variableStates[index];
		int digit = this->digits[index];
		program.groups[index].evaluate(vars, digit);
		if (index + 1 >= this->variableStates.size()) {
			this->variableStates.push_back(vars);
		}
		else {
			this->variableStates[index + 1] = vars;
		}
		return vars;
	}
	bool isValid() {
		return this->variableStates.back()["z"] == 0;
	}
	void printDigits() {
		for (int digit : this->digits) {
			cout << digit;
		}
	}
	void printStates() {
		for (int i = 0; i < this->variableStates.size(); i++) {
			cout << "Vars " << i << ": ";
			this->variableStates[i].print();
			cout << "\n";
		}
	}
};

void day24() {
	cout << "== Day 24 ==\n";

	// Load file
	ifstream file;
	file.open(getFolder(__FILE__) + "/input.txt");

	Program program;
	string line;
	while (file) {
		getline(file, line);
		if (line == "") {
			continue;
		}
		program.addInstruction(line);
	}
	cout << "Variables: ";
	for (string var: program.variableNames) {
		cout << var << " ";
	}
	cout << "\n";

	int groupsWhereXCanBeFalse = 0;
	for (InstructionGroup& instGroup : program.groups) {
		instGroup.checkIfXCanBeFalse();
		if (instGroup.xCanBeFalse) {
			groupsWhereXCanBeFalse++;
		}
	}
	cout << "Groups where x can be false: " << groupsWhereXCanBeFalse << "\n";

	/*
	// Part 1: find largest valid 14-digit model number
	// Start with fourteen 9s
	Model model(14, 9, program.variableNames);

	// From left to right, decrement digits until valid
	int i = 0;
	while (true) {
		model.evaluateDigit(program, i);
		// If x can be false, it must in order to be valid
		if (program.groups[i].xCanBeFalse &&
		    model.variableStates[i + 1]["x"] != 0) {
			// Invalid: decrement this digit, and
			// decrement preceding digits in case of rollover
			model.printDigits();
			cout << " is invalid\n";
			model.digits[i]--;
			while (model.digits[i] <= 0) {
				model.digits[i] = 9;
				i--;
				model.digits[i]--;
			}
			continue;
		}
		// Move on to next digit
		i++;
		if (i >= model.digits.size()) {
			// All digits valid: done
			break;
		}
		model.digits[i] = 9;
	}

	assert(model.isValid());
	cout << "Largest valid number: ";
	model.printDigits();
	cout << "\n";
	*/

	// Part 2: find smallest valid 14-digit model number
	// Start with fourteen 1s
	Model model(14, 1, program.variableNames);

	// From left to right, decrement digits until valid
	int i = 0;
	while (true) {
		model.evaluateDigit(program, i);
		// If x can be false, it must in order to be valid
		if (program.groups[i].xCanBeFalse &&
			model.variableStates[i + 1]["x"] != 0) {
			// Invalid: increment this digit, and
			// increment preceding digits in case of rollover
			model.printDigits();
			cout << " is invalid\n";
			model.digits[i]++;
			while (model.digits[i] > 9) {
				model.digits[i] = 1;
				i--;
				model.digits[i]++;
			}
			continue;
		}
		// Move on to next digit
		i++;
		if (i >= model.digits.size()) {
			// All digits valid: done
			break;
		}
		model.digits[i] = 1;
	}

	assert(model.isValid());
	cout << "Smallest valid number: ";
	model.printDigits();
	cout << "\n";
}