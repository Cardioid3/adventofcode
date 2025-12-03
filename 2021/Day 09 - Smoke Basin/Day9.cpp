#include <algorithm>
#include <fstream>
#include <iostream>
#include <string>
#include <vector>
#include "../helpers.cpp"
using namespace std;

vector<int> localMinima(vector<char> thisLine, vector<char> neighbour1, vector<char> neighbour2 = {}) {
	vector<int> minima;
	for (int i = 0; i < thisLine.size(); i++) {
		char thisValue = thisLine[i];
		// Check if all neighbours are bigger
		if ((i == 0 || thisLine[i - 1] > thisValue) &&
			(neighbour1[i] >= thisValue) &&
			(neighbour2.size() == 0 || neighbour2[i] > thisValue) &&
			(i == thisLine.size() - 1 || thisLine[i + 1] > thisValue)) {
			minima.push_back(i);
		}
	}
	return minima;
}

int char2int(char x) {
	return x - '0';
}

void day9() {
	cout << "== Day 9 ==\n";

	// Load file
	ifstream file;
	file.open(getFolder(__FILE__) + "/input.txt");

	// Part 1: sum of values of local minima of 2d grid + 1
	vector<vector<char>> grid;
	vector<vector<char>> lineWindow;
	vector<pair<int, int>> minima;
	string line;
	int sum = 0;
	int y = 0;
	while (getline(file, line)) {
		vector<char> lineVec(line.begin(), line.end());
		grid.push_back(lineVec);
		lineWindow.push_back(lineVec);
		if (lineWindow.size() > 3) {
			// Remove element 1 to "slide" window
			lineWindow.erase(lineWindow.begin());
		}
		if (lineWindow.size() == 2) {
			// Top row
			vector<int> min = localMinima(lineWindow[0], lineWindow[1]);
			for (int x : min) {
				minima.push_back({ y - 1, x });
				sum += char2int(lineWindow[0][x]) + 1;
			}
		}
		else if (lineWindow.size() == 3) {
			// Middle rows
			vector<int> min = localMinima(lineWindow[1], lineWindow[0], lineWindow[2]);
			for (int x : min) {
				minima.push_back({ y - 1, x });
				sum += char2int(lineWindow[1][x]) + 1;
			}
		}
		y++;
	}
	// Bottom row
	vector<int> min = localMinima(lineWindow[2], lineWindow[1]);
	for (int x : min) {
		minima.push_back({ y - 1, x });
		sum += char2int(lineWindow[2][x]) + 1;
	}

	/*cout << "Positions of local minima: ";
	for (pair<int, int> yx : minima) {
		cout << "(" << yx.first << "," << yx.second << ") ";
	}
	cout << "\n";*/
	cout << "Sum of local minima: " << sum << "\n";

	// Part 2: largest basins (connected regions)
	vector<int> basinSizes;
	for (int i = 0; i < minima.size(); i++) {
		// Iteratively expand region from minimum
		vector<pair<int, int>> openList = { minima[i] };
		vector<pair<int, int>> closedList;
		basinSizes.push_back(0);
		while (openList.size() > 0) {
			pair<int, int> yx = openList[0];
			openList.erase(openList.begin());

			// Check if point has been visited
			bool visited = false;
			for (pair<int, int> cl : closedList) {
				if (cl == yx) { visited = true; break; }
			}
			if (visited) { continue; }

			closedList.push_back(yx);
			basinSizes[i]++;

			// Add neighbours with larger non-9 value to queue
			int y = yx.first;
			int x = yx.second;
			int value = char2int(grid[y][x]);
			if (y > 0) {
				int top = char2int(grid[y - 1][x]);
				if (top < 9 && top > value) {
					openList.push_back({ y - 1, x });
				}
			}
			if (x > 0) {
				int left = char2int(grid[y][x - 1]);
				if (left < 9 && left > value) {
					openList.push_back({ y, x - 1 });
				}
			}
			if (y < grid.size() - 1) {
				int bottom = char2int(grid[y + 1][x]);
				if (bottom < 9 && bottom > value) {
					openList.push_back({ y + 1, x });
				}
			}
			if (x < grid[y].size() - 1) {
				int right = char2int(grid[y][x + 1]);
				if (right < 9 && right > value) {
					openList.push_back({ y, x + 1 });
				}
			}
		}
	}
	// Sort descending
	sort(basinSizes.begin(), basinSizes.end(), [](int a, int b) {return a > b;});

	/*cout << "Basin sizes: ";
	for (int size : basinSizes) {
		cout << size << " ";
	}
	cout << "\n";*/
	int sizeProd = basinSizes[0] * basinSizes[1] * basinSizes[2];
	cout << "Product of largest three basins: " << sizeProd << "\n";
}