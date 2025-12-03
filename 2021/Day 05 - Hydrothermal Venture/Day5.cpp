#include <algorithm>
#include <iostream>
#include <fstream>
#include <regex>
#include <set>
#include <string>
#include "../helpers.cpp"
using namespace std;

const int height = 1000;
const int width = 1000;

// Full grid (stack overflow error on this array size)
/*void addVent(int (&grid)[height][width], int (&doubles)[height][width], int y, int x) {
    if (grid[y][x]) {
        doubles[y][x] = true;
    }
    else {
        grid[y][x] = true;
    }
}
*/
// Sparse
void addVent(set<int>(&grid)[height], set<int>(&doubles)[height], int y, int x) {
    if (grid[y].count(x) != 0) {
        if (doubles[y].count(x) == 0) {
            doubles[y].insert(x);
        }
    }
    else {
        grid[y].insert(x);
    }
}

void day5() {
	cout << "== Day 5 ==\n";

    // Load file
    ifstream file;
    file.open(getFolder(__FILE__) + "/input.txt");

    // Part 1: overlaps between horizontal and vertical lines
    // Full grid
    /*
    bool grid[height][width] = { 0 };
    bool doubles[height][width] = { 0 };
    */
    // Sparse
    set<int> grid[height];
    set<int> doubles[height];

    string line;
    regex pattern("(\\d+)\\,(\\d+) -> (\\d+)\\,(\\d+)");
    smatch matches;
    while (file) {
        getline(file, line);
        if (line == "") {
            break;
        }
        bool match = regex_match(line, matches, pattern);
        if (!match) {
            cerr << "No match for line: " << line << "\n";
        }
        else {
            int x1 = stoi(matches[1]);
            int y1 = stoi(matches[2]);
            int x2 = stoi(matches[3]);
            int y2 = stoi(matches[4]);
            if (x1 == x2) { // vertical line
                if (y1 > y2) {
                    swap(y1, y2);
                }
                for (int y = y1; y <= y2; y++) {
                    addVent(grid, doubles, y, x1);
                }
            } else if (y1 == y2) { // horizontal line
                if (x1 > x2) {
                    swap(x1, x2);
                }
                for (int x = x1; x <= x2; x++) {
                    addVent(grid, doubles, y1, x);
                }
            }
        }
    }
    int numDoubles = 0;
    // Full grid
    /*for (int y = 0; y < height; y++) {
        for (int x = 0; x < height; x++) {
            if (doubles[y][x]) {
                numDoubles++;
            }
        }
    }*/
    // Sparse
    for (int y = 0; y < height; y++) {
        numDoubles += doubles[y].size();
    }

    cout << "Number of intersections (orthogonal): " << numDoubles << "\n";

    // Part 2: overlaps including diagonals
    file.clear();
    file.seekg(0, file.beg);
    while (file) {
        getline(file, line);
        if (line == "") {
            break;
        }
        bool match = regex_match(line, matches, pattern);
        if (!match) {
            cerr << "No match for line: " << line << "\n";
        }
        else {
            int x1 = stoi(matches[1]);
            int y1 = stoi(matches[2]);
            int x2 = stoi(matches[3]);
            int y2 = stoi(matches[4]);
            if ((x1 != x2) && (y1 != y2)) { // diagonal line
                if (y1 > y2) {
                    swap(x1, x2);
                    swap(y1, y2);
                }
                // flip X counter if line goes bottom left to top right
                int dx = x2 > x1 ? 1 : -1;
                for (int inc = 0; inc <= y2 - y1; inc++) {
                    addVent(grid, doubles, y1 + inc, x1 + dx*inc);
                }
            }
        }
    }
    numDoubles = 0;
    // Full grid
    /*for (int y = 0; y < height; y++) {
        for (int x = 0; x < height; x++) {
            if (doubles[y][x]) {
                numDoubles++;
            }
        }
    }*/
    // Sparse
    for (int y = 0; y < height; y++) {
        numDoubles += doubles[y].size();
    }

    cout << "Number of intersections (including diagonals): " << numDoubles << "\n";
}