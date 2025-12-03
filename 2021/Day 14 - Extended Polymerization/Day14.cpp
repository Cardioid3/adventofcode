#include <algorithm>
#include <fstream>
#include <iostream>
#include <list>
#include <map>
#include <regex>
#include <string>
#include "../helpers.cpp"
using namespace std;
using CountValue = unsigned long long int;

void day14() {
	cout << "== Day 14 ==\n";

	// Load file
	ifstream file;
	file.open(getFolder(__FILE__) + "/input.txt");

	// Read starting polymer & insertion rules
	string line;
	getline(file, line);
	list<char> polymer(line.begin(), line.end());
	list<char> startPolymer = polymer;
	getline(file, line); // empty line

	map<string, char> insertRules;
	regex pattern("(\\w\\w) -> (\\w)");
	smatch matches;
	while (getline(file, line)) {
		bool match = regex_match(line, matches, pattern);
		if (!match) {
			cerr << "No match for line: " << line << "\n";
			continue;
		}
		string between = matches[1];
		string newChar = matches[2];
		insertRules[between] = newChar[0];
	}

	// Part 1: abundance of each element after 10 steps
	int numSteps = 10;
	list<char>::iterator it;
	for (int i = 0; i < numSteps; i++) {
		/*if (i < 5) {
			cout << "Step " << i << ": ";
			for (char el : polymer) {
				cout << el;
			}
			cout << "\n";
		}*/
		char lastEl = ' ';
		char thisEl = ' ';
		for (it = polymer.begin(); it != polymer.end(); ++it) {
			thisEl = *it;
			if (lastEl != ' ') {
				string elementPair = { lastEl , thisEl };
				if (insertRules.count(elementPair)) {
					polymer.insert(it, insertRules[elementPair]);
				}
			}
			lastEl = thisEl;
		}
	}

	map<char, CountValue> occurences;
	for (char el : polymer) {
		occurences[el]++;
	}
	cout << "Element abundances after " << numSteps << " steps:\n";
	CountValue most = 0;
	CountValue least = polymer.size();
	for (const pair<char, CountValue>& item : occurences) {
		char element = item.first;
		CountValue count = item.second;
		cout << element << ":" << count << " ";
		most = max(most, count);
		least = min(least, count);
	}
	cout << "\nDifference between most and least common: " << (most - least) << "\n\n";

	// For part 2 (40 steps), let's find a method that doesn't overflow system memory
	numSteps = 40;

	// Keep track of the amount of each pair of adjacent elements
	map<string, CountValue> pairCounts;
	char lastEl = ' ';
	char thisEl = ' ';
	for (it = startPolymer.begin(); it != startPolymer.end(); ++it) {
		thisEl = *it;
		if (lastEl != ' ') {
			string elementPair = { lastEl , thisEl };
			pairCounts[elementPair]++;
		}
		lastEl = thisEl;
	}

	// Iteratively add new pairs formed by inserted elements
	map<string, CountValue> newCounts = pairCounts;
	for (int i = 0; i < numSteps; i++) {
		for (pair<string, CountValue> item : pairCounts) {
			string elementPair = item.first;
			CountValue count = item.second;
			if (insertRules.count(elementPair)) {
				string newPair1 = { elementPair[0], insertRules[elementPair] };
				string newPair2 = { insertRules[elementPair], elementPair[1] };
				newCounts[elementPair] -= count;
				newCounts[newPair1] += count;
				newCounts[newPair2] += count;
			}
		}
		pairCounts = newCounts;
	}

	// Count the elements by summing the pairs
	// (adding the start and end element so each element is counted twice)
	occurences.clear();
	occurences[startPolymer.front()]++;
	occurences[startPolymer.back()]++;
	CountValue totalPairs = 0;
	for (pair<string, CountValue> item : pairCounts) {
		string elementPair = item.first;
		CountValue count = item.second;
		occurences[elementPair[0]] += count;
		occurences[elementPair[1]] += count;
		totalPairs += count;
	}

	cout << "Element abundances after " << numSteps << " steps:\n";
	most = 0;
	least = totalPairs;
	for (const pair<char, CountValue>& item : occurences) {
		char element = item.first;
		CountValue count = item.second / 2;
		cout << element << ":" << count << " ";
		most = max(most, count);
		least = min(least, count);
	}
	cout << "\nDifference between most and least common: " << (most - least) << "\n";
}