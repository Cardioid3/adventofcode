#include <assert.h>
#include <fstream>
#include <iostream>
#include <map>
#include <sstream>
#include <string>
#include <utility>
#include <vector>
#include "../helpers.cpp"
using namespace std;
//using Instruction = pair<string, vector<string>>;
using Variables = map<string, int>;

class ModelNumber {
public:
	vector<int> digits;
	ModelNumber(int digitCount, int digitValue) {
		vector<int> digits(digitCount, digitValue);
		this->digits = digits;
	}
	void print() {
		for (int digit : this->digits) {
			cout << digit;
		}
	}
	void operator--(int) {
		// Decrement number, skipping any numbers with zeros
		// Decrement last digit
		int i = this->digits.size() - 1;
		this->digits[i]--;
		// Roll back to 9 and decrement next digit
		while (this->digits[i] <= 0) {
			this->digits[i] = 9;
			i--;
			this->digits[i]--;
		}
	}
};

class Instruction {
public:
	string function;
	string targetVariable;
	bool isConstant;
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
				this->isConstant = true;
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

class Program {
public:
	vector<Instruction> instructions;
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

		Instruction inst(func, args);
		this->instructions.push_back(inst);
	}
	map<string, int> evaluate(ModelNumber input) {
		Variables vars;
		vector<int>::iterator inputDigit = input.digits.begin();
		for (Instruction& inst : this->instructions) {
			int inputValue = 0;
			if (inst.function == "inp") { // Assign digit from input
				inputValue = *inputDigit;
				++inputDigit;
			}
			inst.evaluate(vars, inputValue);
		}
		return vars;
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

	// Part 1: find largest valid 14-digit model number
	// Start with fourteen 9s
	ModelNumber model(14, 9);
	bool isValid = false;
	while (true) {
		map<string, int> vars = program.evaluate(model);
		// Model is valid if z == 0
		if (vars["z"] == 0) {
			model.print();
			cout << " is valid!\n";
			break;
		}
		model.print();
		cout << " is invalid\n";
		model--;
	}
}