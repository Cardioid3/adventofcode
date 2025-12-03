#include <algorithm>
#include <fstream>
#include <iostream>
#include <set>
#include <sstream>
#include <string>
#include <vector>
#include "../helpers.cpp"
using namespace std;

// Digits by number of segments:
// 2: [1]
// 3: [7]
// 4: [4]
// 5: [2,3,5]
// 6: [0,6,9]
// 7: [8]
const int numDigits = 10;
const int numSegments = 7;

vector<char> diff(vector<char> a, vector<char> b, bool print=false) {
	vector<char> result(numSegments);
	vector<char>::iterator end = set_difference(a.begin(), a.end(),
	                                            b.begin(), b.end(),
	                                            result.begin());
	result.resize(end - result.begin());
	if (print) {
		for (char c : a) { cout << c; }
		cout << " - ";
		for (char c : b) { cout << c; }
		cout << " = ";
		for (char c : result) { cout << c; }
		cout << "\n";
	}
	return result;
}

void printSegments(vector<char> segments) {
	for (char s : segments) {
		cout << s;
	}
}

class SegmentMap {
public:
	vector<char> digits[numDigits];
	vector<vector<char>> len5;
	vector<vector<char>> len6;
	void addDigit(string input) {
		vector<char> segments(input.begin(), input.end());
		sort(segments.begin(), segments.end());
		switch (segments.size()) {
		case 2:
			//printSegments(segments); cout << " is 1\n";
			this->digits[1] = segments;
			break;
		case 3:
			//printSegments(segments); cout << " is 7\n";
			this->digits[7] = segments;
			break;
		case 4:
			//printSegments(segments); cout << " is 4\n";
			this->digits[4] = segments;
			break;
		case 5:
			this->len5.push_back(segments);
			break;
		case 6:
			this->len6.push_back(segments);
			break;
		case 7:
			//printSegments(segments); cout << " is 8\n";
			this->digits[8] = segments;
			break;
		}
	}
	void decode() {
		// Length-5 digits
		// Only "3" has both segments of "1"
		for (vector<char> digit : len5) {
			vector<char> emptyIf3 = diff(digits[1], digit);
			if (emptyIf3.size() == 0) {
				//printSegments(digit); cout << " is 3\n";
				digits[3] = digit;
				len5.erase(remove(len5.begin(), len5.end(), digit));
				break;
			}
		}
		// Find "5" by removing horizontal segments and comparing with "4"
		vector<char> allHoriz = diff(digits[3], digits[1]);
		for (vector<char> digit : len5) {
			vector<char> vert = diff(digit, allHoriz);
			vector<char> emptyIf5 = diff(vert, digits[4]);
			if (emptyIf5.size() == 0) {
				//printSegments(digit); cout << " is 5\n";
				digits[5] = digit;
				len5.erase(remove(len5.begin(), len5.end(), digit));
				break;
			}
		}
		// Remaining digit is 2
		digits[2] = *len5.begin();
		//printSegments(digits[2]); cout << " is 2\n";

		// Length-6 digits
		// Find "6" by checking absence of segment C (top right)
		vector<char> topRight = diff(digits[4], digits[5]);
		for (vector<char> digit : len6) {
			if (diff(topRight, digit).size() != 0) {
				//printSegments(digit); cout << " is 6\n";
				digits[6] = digit;
				len6.erase(remove(len6.begin(), len6.end(), digit));
				break;
			}
		}
		// Use segment E (bottom left) to distinguish "0" and "9"
		vector<char> bottomLeft = diff(digits[6], digits[5]);
		for (vector<char> digit : len6) {
			if (diff(bottomLeft, digit).size() != 0) {
				//printSegments(digit); cout << " is 9\n";
				digits[9] = digit;
				len6.erase(remove(len6.begin(), len6.end(), digit));
				break;
			}
		}
		digits[0] = *len6.begin();
		//printSegments(digits[0]); cout << " is 0\n";
	}
	int convert(string input) {
		vector<char> segments(input.begin(), input.end());
		sort(segments.begin(), segments.end());
		for (int i = 0; i < numDigits; i++) {
			if (segments == digits[i]) {
				return i;
			}
		}
		cerr << "Digit not found: ";
		for (char s : segments) { cerr << s; }
		cerr << "\n";
		return -1;
	}
	void printDigits() {
		for (int i = 0; i < numDigits; i++) {
			if (digits[i].size() == 0) {
				cerr << "Digit " << i << "undefined";
			}
			cout << i << ":"; printSegments(digits[i]); cout << " ";
		}
		cout << "\n";
	}
};

void day8() {
	cout << "== Day 8 ==\n";

	// Load file
	ifstream file;
	file.open(getFolder(__FILE__) + "/input.txt");

	string line;
	int digitCounts[numDigits] = { 0 };
	int totalSum = 0;
	while (getline(file, line)) {
		SegmentMap map;

		// Get the ten patterns
		stringstream signal(line);
		string segments;
		while (signal) {
			getline(signal, segments, ' ');
			if (segments == "|") {
				// Separator between patterns and outputs
				break;
			}
			map.addDigit(segments);
		}
		map.decode();
		//map.printDigits();

		//cout << "Output digits: ";
		// Decode the four output digits
		string outputNumber = "";
		while (getline(signal, segments, ' ')) {
			int digit = map.convert(segments);
			digitCounts[digit]++;
			//cout << segments << "=" << digit << " ";
			outputNumber += to_string(digit);
		}
		totalSum += stoi(outputNumber);
	}
	cout << "Digit counts: ";
	for (int i = 0; i < numDigits; i++) {
		cout << i << ":" << digitCounts[i] << " ";
	}
	cout << "\n";

	// Part 1: number of occurrences of 1, 4, 7, 8
	int numSimple = digitCounts[1] + digitCounts[4] + digitCounts[7] + digitCounts[8];
	cout << "Number of 1s, 4s, 7s, 8s: " << numSimple << "\n";

	// Part 2: sum of four-digit output numbers
	cout << "Sum of outputs: " << totalSum << "\n";
}