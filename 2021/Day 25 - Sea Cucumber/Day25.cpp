#include <fstream>
#include <iostream>
#include <sstream>
#include <string>
#include <vector>
#include "../helpers.cpp"
using namespace std;

enum class Cell {Empty, East, South};

void day25() {
	cout << "== Day 25 ==\n";

	// Load file
	ifstream file;
	file.open(getFolder(__FILE__) + "/input.txt");

	// Get grid size before actually reading data
	int width = 0;
	int height = 0;
	vector<vector<Cell>> grid;
	string line;
	while (getline(file, line)) {
		vector<Cell> row;
		for (string::iterator c = line.begin(); c != line.end(); ++c) {
			char type = *c;
			if (type == '.') {
				row.push_back(Cell::Empty);
			} else if (type == '>') {
				row.push_back(Cell::East);
			} else if (type == 'v') {
				row.push_back(Cell::South);
			}
		}
		grid.push_back(row);
		width = row.size();
		height++;
	}

	// Part 1: number of steps until no more moves
	int steps = 0;
	int numMoved = 1;
	while (numMoved > 0) {
		/* Print grid
		cout << "Step " << steps << ":\n";
		for (vector<Cell>& row : grid) {
			for (Cell c : row) {
				cout << (c == Cell::Empty ? "." : c == Cell::East ? ">" : "v");
			}
			cout << "\n";
		}
		cout << "\n";
		*/

		numMoved = 0;
		// First, all east-facing cucumbers move if the spot to the right is free
		for (vector<Cell>& row : grid) {
			// Cucumbers can be moved immediately after checking if considered
			// from left to right, except if one wraps back around to the left
			// (which needs to be checked first and performed last)
			bool eastWrap = row[width - 1] == Cell::East && row[0] == Cell::Empty;
			for (int x = 0; x < width - 1; x++) {
				if (row[x] == Cell::East && row[x + 1] == Cell::Empty) {
					row[x] = Cell::Empty;
					row[x + 1] = Cell::East;
					numMoved++;
					// Skip next cell since it can only have the cucumber that just moved
					x++;
				}
			}
			if (eastWrap) {
				row[width - 1] = Cell::Empty;
				row[0] = Cell::East;
				numMoved++;
			}
		}
		// Then, all south-facing cucumbers move if the spot below is free
		for (int x = 0; x < width; x++) {
			// Same deal for vertical wraparound
			bool southWrap = grid[height - 1][x] == Cell::South && grid[0][x] == Cell::Empty;
			for (int y = 0; y < height - 1; y++) {
				if (grid[y][x] == Cell::South && grid[y + 1][x] == Cell::Empty) {
					grid[y][x] = Cell::Empty;
					grid[y + 1][x] = Cell::South;
					numMoved++;
					// Skip next cell since it can only have the cucumber that just moved
					y++;
				}
			}
			if (southWrap) {
				grid[height - 1][x] = Cell::Empty;
				grid[0][x] = Cell::South;
				numMoved++;
			}
		}
		steps++;
		cout << "Moves after step " << steps << ": " << numMoved << "\n";
	}
}