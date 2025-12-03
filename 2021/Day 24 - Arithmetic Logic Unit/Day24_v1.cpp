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
	Variables evaluate(Variables& vars, int inputDigit) {
		vector<Instruction>::iterator inst = this->instructions.begin();
		(*inst).evaluate(vars, inputDigit);
		++inst;
		while (inst != this->instructions.end()) {
			(*inst).evaluate(vars);
			++inst;
		}
		return vars;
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
		Variables vars;
		for (string name : this->variableNames) {
			vars[name] = 0;
		}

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
	Model(int digitCount, int digitValue) {
		vector<int> digits(digitCount, digitValue);
		this->digits = digits;
	}
	Variables evaluate(Program program) {
		this->variableStates.clear();
		Variables vars;
		for (string name : program.variableNames) {
			vars[name] = 0;
		}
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
	void decrement(Program program) {
		// Decrement number, skipping any numbers with zeros
		// Decrement last digit
		int i = this->digits.size() - 1;
		this->digits[i]--;
		// Roll ones back to 9 and decrement previous digit
		while (this->digits[i] <= 0) {
			this->digits[i] = 9;
			i--;
			this->digits[i]--;
		}
		// Rerun program on changed digits
		Variables vars = this->variableStates[i];
		while (i < this->digits.size()) {
			program.groups[i].evaluate(vars, this->digits[i]);
			this->variableStates[i + 1] = vars;
			i++;
		}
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

	// Part 1: find largest valid 14-digit model number
	// Start with fourteen 9s
	Model model(14, 9);
	model.evaluate(program);

	while (!model.isValid()) {
		if (model.digits.back() == 9) {
			model.printDigits();
			cout << " is invalid (z = " << model.variableStates.back()["z"] << ")\n";
		}
		model.decrement(program);
	}
	model.printDigits();
	cout << " is valid!\n";
}