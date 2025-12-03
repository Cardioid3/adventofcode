#include <algorithm>
#include <iostream>
#include <fstream>
#include <map>
#include <string>
#include <vector>
#include "../helpers.cpp"
using namespace std;

void day10() {
	cout << "== Day 10 ==\n";

	// Symbols & scores
	map<char, int> symbols;
	symbols['('] = 1; symbols[')'] = -1;
	symbols['['] = 2; symbols[']'] = -2;
	symbols['{'] = 3; symbols['}'] = -3;
	symbols['<'] = 4; symbols['>'] = -4;

	map<int, int> corruptionPoints;
	corruptionPoints[-1] = 3;
	corruptionPoints[-2] = 57;
	corruptionPoints[-3] = 1197;
	corruptionPoints[-4] = 25137;

	// Load file
	ifstream file;
	file.open(getFolder(__FILE__) + "/input.txt");

	string line;
	int corruptScore = 0;
	vector<long long int> incompleteScores;
	while (getline(file, line)) {
		// Part 1: sum of scores for first wrong closing bracket per line
		vector<int> opened;
		bool corrupt = false;
		for (char c : line) {
			int sym = symbols[c];
			if (sym > 0) {
				// Opening bracket
				opened.push_back(sym);
			}
			else {
				// Closing bracket
				int lastOpen = opened.back();
				if (lastOpen + sym != 0) {
					// mismatch
					corrupt = true;
					corruptScore += corruptionPoints[sym];
					break;
				}
				opened.pop_back();
			}
		}

		// Part 2: median score for missing closing brackets in non-corrupt lines
		if (!corrupt) {
			long long int incScore = 0;
			while (opened.size() > 0) {
				incScore *= 5;
				// Add value (1-4) of last symbol
				incScore += opened.back();
				opened.pop_back();
			}
			incompleteScores.push_back(incScore);
			cout << "Score added: " << incScore << "\n";
		}
	}

	sort(incompleteScores.begin(), incompleteScores.end());
	long long int medianIncScore = incompleteScores[(incompleteScores.size() - 1) / 2];
	cout << "Total corruption score: " << corruptScore << "\n";
	cout << "Median incompleteness score: " << medianIncScore << "\n";
}