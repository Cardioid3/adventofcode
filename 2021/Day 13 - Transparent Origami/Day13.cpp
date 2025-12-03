#include <array>
#include <iostream>
#include <fstream>
#include <map>
#include <regex>
#include <set>
#include <string>
#include <vector>
#include "../helpers.cpp"
using namespace std;

void day13() {
	cout << "== Day 13 ==\n";

	// Load file
	ifstream file;
	file.open(getFolder(__FILE__) + "/input.txt");

	string line;
	regex dotPattern("(\\d+),(\\d+)");
	regex foldPattern("fold along ([xy])=(\\d+)");
	smatch matches;

	// Get dots
	set<array<int, 2>> dots;
	while (getline(file, line)) {
		if (line == "") {
			// Separator between dots & folds
			break;
		}
		bool match = regex_match(line, matches, dotPattern);
		if (!match) {
			cerr << "No match for line: " << line << "\n";
			continue;
		}
		int x = stoi(matches[1]);
		int y = stoi(matches[2]);
		dots.insert({ y, x });
	}
	cout << "Initial number of points: " << dots.size() << "\n";

	// Fold instructions
	int numFolds = 0;
	while (getline(file, line)) {
		bool match = regex_match(line, matches, foldPattern);
		if (!match) {
			cerr << "No match for line: " << line << "\n";
			continue;
		}
		int axis = matches[1] == "y" ? 0 : 1;
		int coord = stoi(matches[2]);

		set<array<int, 2>>::reverse_iterator it = dots.rbegin();
		while (it != dots.rend()) {
			array<int, 2> pos = *it;
			if (pos[axis] > coord) {
				// Mirror point
				dots.erase(pos);
				pos[axis] = 2 * coord - pos[axis];
				dots.insert(pos);
			}
			else {
				++it;
			}
		}

		numFolds++;
		cout << "Number of points after fold " << numFolds << ": " << dots.size() << "\n";
	}

	// Iterate and print dots in order
	cout << "Result: \n";
	int currentY = 0;
	int currentX = 0;
	for (array<int, 2> pos : dots) {
		while (pos[0] > currentY) {
			cout << "\n";
			currentY++;
			currentX = 0;
		}
		while (pos[1] > currentX) {
			cout << " ";
			currentX++;
		}
		cout << "#";
		currentX++;
	}
	cout << "\n";
}