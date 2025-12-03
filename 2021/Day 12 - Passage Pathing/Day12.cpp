#include <iostream>
#include <fstream>
#include <map>
#include <regex>
#include <set>
#include <string>
#include <vector>
#include "../helpers.cpp"
using namespace std;

class Path {
public:
	vector<string> caves;
	bool smallCaveRevisited = false;
	string position() {
		return caves.back();
	}
	void moveTo(string cave) {
		caves.push_back(cave);
	}
	int visitCount(string cave) {
		int count = 0;
		for (string c : caves) {
			if (c == cave) {
				count++;
			}
		}
		return count;
	}
	void print() {
		for (string c : caves) {
			cout << c << " ";
		}
		cout << "\n";
	}
};

void day12() {
	cout << "== Day 12 ==\n";

	// Load file
	ifstream file;
	file.open(getFolder(__FILE__) + "/input.txt");

	// Map the cave connections
	map<string, vector<string>> connections;
	string line;
	regex pattern("(\\w+)\\-(\\w+)");
	smatch matches;
	while (getline(file, line)) {
		bool match = regex_match(line, matches, pattern);
		if (!match) {
			cerr << "No match for line: " << line << "\n";
			continue;
		}
		string from = matches[1];
		string to = matches[2];
		connections[from].push_back(to);
		connections[to].push_back(from);
	}

	// Part 1: List the possible routes that don't visit lowercase caves twice
	Path start;
	start.moveTo("start");
	vector<Path> pathQueue = { start };
	int completePaths = 0;
	while (pathQueue.size() != 0) {
		Path path = pathQueue.back();
		pathQueue.pop_back();

		if (path.position() == "end") {
			completePaths++;
			continue;
		}

		for (string next : connections[path.position()]) {
			// Dón't add if next is a previously visited small cave
			bool isSmall = (int)next[0] >= 96;
			if (isSmall && path.visitCount(next) > 0) {
				continue;
			}
			Path newPath = path;
			newPath.moveTo(next);
			pathQueue.push_back(newPath);
		}
	}
	cout << "Number of paths (small caves once): " << completePaths << "\n";

	// Part 2: List the possible routes that may visit a single lowercase caves twice
	pathQueue = { start };
	completePaths = 0;
	while (pathQueue.size() != 0) {
		Path path = pathQueue.back();
		pathQueue.pop_back();

		if (path.position() == "end") {
			completePaths++;
			continue;
		}

		for (string next : connections[path.position()]) {
			// Dón't add if next is a previously visited small cave (except one)
			bool isSmall = (int)next[0] >= 96;
			int visitCount = path.visitCount(next);
			if (isSmall && visitCount > 1) {
				continue;
			}
			else if (isSmall && visitCount == 1 &&
			         (next == "start" || next == "end" || path.smallCaveRevisited)) {
				continue;
			}
			Path newPath = path;
			newPath.moveTo(next);
			if (isSmall && newPath.visitCount(next) > 1) {
				newPath.smallCaveRevisited = true;
			}
			pathQueue.push_back(newPath);
		}
	}
	cout << "Number of paths (single small cave twice): " << completePaths << "\n";
}