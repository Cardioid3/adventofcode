#include <assert.h>
#include <fstream>
#include <iostream>
#include <list>
#include <regex>
#include <string>
#include <vector>
#include "../helpers.cpp"
using namespace std;

class RangeList {
public:
	char axis; // incremented for each recursion level: w -> x -> y -> z
	int rangeStart;
	int rangeEnd;
	list<RangeList> children;
	RangeList(char axis, int start, int end) {
		this->axis = axis;
		assert(start <= end);
		this->rangeStart = start;
		this->rangeEnd = end;
	};
	long long int count() {
		long long int rangeLength = this->rangeEnd - this->rangeStart + 1;
		if (this->children.size() == 0) {
			return rangeLength;
		}
		else {
			long long int childSize = 0;
			for (RangeList &child : this->children) {
				childSize += child.count();
			}
			return rangeLength * childSize;
		}
	}
	RangeList split(list<RangeList>::iterator it, int at) {
		// New range for first half; child at *it becomes second half
		RangeList newRange = *it;
		newRange.rangeEnd = at - 1;
		it->rangeStart = at;
		this->children.insert(it, newRange);
		return newRange;
	}
	bool flip(bool newValue, list<int> coords) {
		// Returns whether to keep the range (not fully removed)
		if (coords.size() == 0) {
			// Base level: stop recursion
			return newValue;
		}
		int inputStart = coords.front(); coords.pop_front();
		int inputEnd = coords.front(); coords.pop_front();
		assert(inputStart <= inputEnd);

		// Search for overlapping child ranges
		list<RangeList>::iterator it = this->children.begin();
		int pos = inputStart;
		while (it != this->children.end() && (*it).rangeEnd < inputStart) {
			// Skip children fully to the left of input
			++it;
		}
		if (it != this->children.end()) {
			// Split child range if start is inside
			if (inputStart > it->rangeStart) {
				RangeList newRange = this->split(it, inputStart);
				// If end is also in this range: hold off on flip &
				// stay inside for another split
				if (inputEnd < it->rangeEnd) {
					pos = inputStart;
				}
				else {
					bool keep = it->flip(newValue, coords);
					pos = it->rangeEnd + 1;
					if (!keep) { this->children.erase(it--); }
					++it;
				}
			}
			while (it != this->children.end() && pos <= inputEnd) {
				if (pos < it->rangeStart) {
					// Between ranges: add new range if "on"
					if (newValue) {
						RangeList newRange(this->axis + 1, pos,
						                   min(it->rangeStart - 1, inputEnd));
						this->children.insert(it, newRange);
						prev(it)->flip(newValue, coords);
					}
					pos = it->rangeStart;
					if (pos > inputEnd) { break; }
				}
				// Overlaps next range: split or change
				if (inputEnd < it->rangeEnd) {
					RangeList newRange = this->split(it, inputEnd + 1);
					bool keep = prev(it)->flip(newValue, coords);
					pos = it->rangeEnd + 1;
					if (!keep) { this->children.erase(prev(it)); }
				}
				else {
					bool keep = it->flip(newValue, coords);
					pos = it->rangeEnd + 1;
					if (!keep) {
						// Skip increment at end of loop (decrementing fails if it == begin())
						this->children.erase(it++);
						continue;
					}
				}
				++it;
			}
		}
		if (pos <= inputEnd && newValue) {
			// Add new range to the end
			RangeList newRange(this->axis + 1, pos, inputEnd);
			this->children.push_back(newRange);
			prev(this->children.end())->flip(newValue, coords);
		}
		return this->children.size() > 0;
	}
	void print(int numLevels=-1, string indent="") {
		cout << indent << " " << this->axis << "=" << this->rangeStart
		     << ".." << this->rangeEnd << " (" << this->count() << ")\n";
		if (numLevels != 0) {
			for (RangeList child : this->children) {
				child.print(numLevels - 1, indent + "-");
			}
		}
	}
};

void day22() {
	cout << "== Day 22 ==\n";

	// Load file
	ifstream file;
	file.open(getFolder(__FILE__) + "/input.txt");

	// Part 1: number of "on" squares after series of flips
	int part = 1;
	int part1Limit = 50;
	// Use nested lists of ranges of "on"s
	RangeList ranges('w', 0, 0);

	string line;
	regex pattern("(on|off) x=(\\-?\\d+)\\.\\.(\\-?\\d+),y=(\\-?\\d+)\\.\\.(\\-?\\d+),z=(\\-?\\d+)\\.\\.(\\-?\\d+)");
	smatch matches;
	while (getline(file, line)) {
		bool match = regex_match(line, matches, pattern);
		if (!match) {
			cerr << "Unmatched line: " << line << "\n";
		}
		bool newValue = matches[1] == "on";
		list<int> coords;
		for (int i = 2; i <= 7; i++) {
			coords.push_back(stoi(matches[i]));
			if (part == 1 && abs(stoi(matches[i])) > part1Limit) {
				// Print result of part 1
				cout << "Number of 'on' squares in size-" << part1Limit
				     << " square: " << ranges.count() << "\n";
				part = 2;
			}
		}
		//cout << "== Input: " << line << " ==\n";
		ranges.flip(newValue, coords);
		//ranges.print(0);
	}
	cout << "Total number of 'on' squares: " << ranges.count() << "\n";
}