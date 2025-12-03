#include <fstream>
#include <iostream>
#include <list>
#include <string>
#include <vector>
#include "../helpers.cpp"
using namespace std;
using Value = long long int;

int readBits(ifstream& file, list<bool>& bitQueue, bool& eof,
             int& numBits, int amount) {
	int out = 0;
	char hex;
	for (int i = 0; i < amount; i++) {
		if (bitQueue.empty()) {
			if (!file.get(hex)) {
				// End of file
				eof = true;
				break;
			}
			// Decode hex nibble (asc99 <64 -> 0-9; >64 -> A-F/a-f)
			int value = hex < 0x40 ? (hex % 0x10) : (hex % 0x20 + 9);
			for (int j = 0; j < 4; j++) {
				bitQueue.push_front(value & 1);
				value = value >> 1;
			}
		}
		// Add bit to end
		out = out << 1;
		out += bitQueue.front();
		bitQueue.pop_front();
		numBits++;
	}
	return out;
}

// Forward declaration (necessary since these function recursively invoke each other)
Value readPacket(ifstream& file, list<bool>& bitQueue, bool& eof,
                 int& numBits, int& versionSum);

Value readLiteral(ifstream& file, list<bool>& bitQueue, bool& eof,
                  int& numBits, int& versionSum) {
	Value value = 0;
	int continueFlag = 1;
	while (continueFlag) {
		// Read groups of five bits until one begins with 0
		int group = readBits(file, bitQueue, eof, numBits, 5);
		continueFlag = group >> 4;
		// Append remaining four bits to value
		value = value << 4;
		value += (group & 0xf);
	}
	return value;
}

vector<Value> readOperator(ifstream& file, list<bool>& bitQueue, bool& eof,
                           int& numBits, int& versionSum) {
	int lengthType = readBits(file, bitQueue, eof, numBits, 1);
	vector<Value> values;
	if (lengthType) {
		// 11 bits for number of sub-packets
		int numPackets = readBits(file, bitQueue, eof, numBits, 11);
		for (int i = 0; i < numPackets; i++) {
			values.push_back(readPacket(file, bitQueue, eof, numBits, versionSum));
		}
	}
	else {
		// 15 bits for total remaining length
		int packetLength = readBits(file, bitQueue, eof, numBits, 15);
		int readUntil = numBits + packetLength;
		while (numBits < readUntil) {
			values.push_back(readPacket(file, bitQueue, eof, numBits, versionSum));
		}
	}
	return values;
}

Value readPacket(ifstream& file, list<bool>& bitQueue, bool& eof,
                 int& numBits, int& versionSum) {
	int version = readBits(file, bitQueue, eof, numBits, 3);
	if (eof) { return 0; }
	versionSum += version;
	int typeID = readBits(file, bitQueue, eof, numBits, 3);
	//cout << "Packet start (version " << version << ", type " << typeID << ")\n";

	Value value = 0;
	vector<Value> subVals;
	if (typeID != 4) {
		// Operator packet: load subpacket values
		subVals = readOperator(file, bitQueue, eof, numBits, versionSum);
		//cout << "Subpacket values: ";
		//for (Value v : subVals) { cout << v << " "; } cout << "\n";
	}

	switch (typeID) {
	case 4:
		// Literal value
		value = readLiteral(file, bitQueue, eof, numBits, versionSum);
		break;

	case 0:
		// Sum
		value = 0;
		for (Value v : subVals) {
			value += v;
		}
		break;

	case 1:
		// Product
		value = 1;
		for (Value v : subVals) {
			value *= v;
		}
		break;

	case 2:
		// Min
		value = subVals[0];
		for (Value v : subVals) {
			if (v < value) { value = v; }
		}
		break;

	case 3:
		// Max
		value = subVals[0];
		for (Value v : subVals) {
			if (v > value) { value = v; }
		}
		break;

	case 5:
		// Greater than
		value = subVals[0] > subVals[1] ? 1 : 0;
		break;

	case 6:
		// Less than
		value = subVals[0] < subVals[1] ? 1 : 0;
		break;

	case 7:
		// Equals
		value = subVals[0] == subVals[1] ? 1 : 0;
		break;

	default:
		cerr << "Unknown type " << typeID << "\n";
		break;
	}

	// Discard padding 0 bits
	/*if (!bitQueue.empty()) {
		bitQueue.clear();
	}*/
	//cout << "Packet value: " << value << "\n";
	return value;
}

void day16() {
	cout << "== Day 16 ==\n";

	// Load file
	ifstream file;
	file.open(getFolder(__FILE__) + "/input.txt");
	list<bool> bitQueue;
	bool eof = false;

	// Part 1: sum of version numbers
	// Part 2: resulting value
	int versionSum = 0;
	int numBits = 0;
	Value value = readPacket(file, bitQueue, eof, numBits, versionSum);

	cout << "Sum of version numbers: " << versionSum << "\n";
	cout << "Expression value: " << value << "\n";
}