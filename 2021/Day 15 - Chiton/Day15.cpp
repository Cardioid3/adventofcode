#include <algorithm>
#include <fstream>
#include <iostream>
#include <set>
#include <string>
#include <vector>
#include "../helpers.cpp"
using namespace std;

class Route {
public:
	vector<pair<int, int>> nodes;
	int weight = 0;
	int heuristic = 0;
	bool operator<(const Route& rhs) const noexcept {
		// descending
		return (this->weight + this->heuristic) > (rhs.weight + rhs.heuristic);
	}
	pair<int, int> position() {
		return this->nodes.back();
	}
	void moveTo(int y, int x) {
		this->nodes.push_back({ y, x });
	}
	void calcHeuristic(pair<int, int> end) {
		// Manhattan distance
		pair<int, int> pos = this->position();
		this->heuristic = abs(end.first - pos.first) + abs(end.second - pos.second);
	}
};

void day15() {
	cout << "== Day 15 ==\n";

	// Load file
	ifstream file;
	file.open(getFolder(__FILE__) + "/input.txt");

	// Make grid
	vector<vector<int>> riskGrid;
	string line;
	int totalRisk = 0;
	while (getline(file, line)) {
		vector<int> row;
		for (char digit : line) {
			int risk = digit - '0';
			row.push_back(risk);
			totalRisk += risk;
		}
		riskGrid.push_back(row);
	}
	int height = riskGrid.size();
	int width = riskGrid[0].size();

	// Part 1: find route with lowest risk
	/* A* pathfinder (slow)
	pair<int, int> start = { 0, 0 };
	pair<int, int> end = { height - 1, width - 1 };

	Route currentRoute;
	currentRoute.moveTo(start.first, start.second);
	currentRoute.calcHeuristic(end);
	vector<Route> openList = { currentRoute };
	while (currentRoute.position() != end) {
		sort(openList.begin(), openList.end());
		currentRoute = openList.back();
		openList.pop_back();
		pair<int, int> pos = currentRoute.position();
		int y = pos.first; int x = pos.second;
		//cout << "Cheapest path length: " << currentRoute.nodes.size()
		//     << ", weight:" << currentRoute.weight
		//     << " heur:" << currentRoute.heuristic << "\n";

		// Move to each neighbour
		if (y > 0) {
			Route newRoute = currentRoute;
			newRoute.moveTo(y - 1, x);
			newRoute.weight += riskGrid[y - 1][x];
			newRoute.calcHeuristic(end);
			openList.push_back(newRoute);
		}
		if (x > 0) {
			Route newRoute = currentRoute;
			newRoute.moveTo(y, x - 1);
			newRoute.weight += riskGrid[y][x - 1];
			newRoute.calcHeuristic(end);
			openList.push_back(newRoute);
		}
		if (y < height - 1) {
			Route newRoute = currentRoute;
			newRoute.moveTo(y + 1, x);
			newRoute.weight += riskGrid[y + 1][x];
			newRoute.calcHeuristic(end);
			openList.push_back(newRoute);
		}
		if (x < width - 1) {
			Route newRoute = currentRoute;
			newRoute.moveTo(y, x + 1);
			newRoute.weight += riskGrid[y][x + 1];
			newRoute.calcHeuristic(end);
			openList.push_back(newRoute);
		}
	}
	cout << "Lowest total risk: " << currentRoute.weight << "\n";
	*/

	// Grid of cumulative risk minima
	vector<vector<int>> minRisk(height, vector<int>(width, totalRisk));
	minRisk[0][0] = 0;
	int pos = 0;
	while (pos < width * height) {
		int y = pos / width;
		int x = pos % width;
		//cout << "Currently at " << y << "," << x << " (" << minRisk[y][x] << ")\n";
		// Check neighbours for possible risk decrease
		vector<int> lowered;
		if (y > 0) {
			int riskThroughHere = minRisk[y][x] + riskGrid[y - 1][x];
			if (riskThroughHere < minRisk[y - 1][x]) {
				//cout << (y - 1) << "," << x << " -> " << riskThroughHere << "\n";
				minRisk[y - 1][x] = riskThroughHere;
				lowered.push_back(pos - width);
			}
		}
		if (x > 0) {
			int riskThroughHere = minRisk[y][x] + riskGrid[y][x - 1];
			if (riskThroughHere < minRisk[y][x - 1]) {
				//cout << y << "," << (x - 1) << " -> " << riskThroughHere << "\n";
				minRisk[y][x - 1] = riskThroughHere;
				lowered.push_back(pos - 1);
			}
		}
		if (x < width - 1) {
			int riskThroughHere = minRisk[y][x] + riskGrid[y][x + 1];
			if (riskThroughHere < minRisk[y][x + 1]) {
				//cout << y << "," << (x + 1) << " -> " << riskThroughHere << "\n";
				minRisk[y][x + 1] = riskThroughHere;
			}
		}
		if (y < height - 1) {
			int riskThroughHere = minRisk[y][x] + riskGrid[y + 1][x];
			if (riskThroughHere < minRisk[y + 1][x]) {
				//cout << (y + 1) << "," << x << " -> " << riskThroughHere << "\n";
				minRisk[y + 1][x] = riskThroughHere;
			}
		}

		// Move to next cell if no earlier cell changed
		lowered.push_back(pos + 1);
		// Move to earliest changed position or next cell
		pos = lowered.front();
	}

	cout << "Lowest total risk (100x100): " << minRisk[height - 1][width - 1] << "\n";

	// Part 2: larger grid
	int scale = 5;
	int height2 = scale * height;
	int width2 = scale * width;
	vector<vector<int>> minRisk2(height2, vector<int>(width2, scale*scale*totalRisk));
	minRisk2[0][0] = 0;
	pos = 0;
	while (pos < width2 * height2) {
		int y = pos / width2;
		int x = pos % width2;
		//cout << "Currently at " << y << "," << x << " (" << minRisk2[y][x] << ")\n";

		// Check neighbours for possible risk decrease
		vector<int> lowered;
		if (y > 0) {
			// 'riskGrid' is repeated 'scale' times in each direction (i.e. mod 'height'/'width');
			// each copy adds 1 to the risks of its neighbours, wrapping 10 to 1
			int risk = riskGrid[(y - 1) % height][x % width] + (y - 1) / height + x / width;
			risk = (risk - 1) % 9 + 1;

			int riskThroughHere = minRisk2[y][x] + risk;
			if (riskThroughHere < minRisk2[y - 1][x]) {
				//cout << (y - 1) << "," << x << " -> " << riskThroughHere << "\n";
				minRisk2[y - 1][x] = riskThroughHere;
				lowered.push_back(pos - width2);
			}
		}
		if (x > 0) {
			int risk = riskGrid[y % height][(x - 1) % width] + y / height + (x - 1) / width;
			risk = (risk - 1) % 9 + 1;

			int riskThroughHere = minRisk2[y][x] + risk;
			if (riskThroughHere < minRisk2[y][x - 1]) {
				//cout << y << "," << (x - 1) << " -> " << riskThroughHere << "\n";
				minRisk2[y][x - 1] = riskThroughHere;
				lowered.push_back(pos - 1);
			}
		}
		if (x < width2 - 1) {
			int risk = riskGrid[y % height][(x + 1) % width] + y / height + (x + 1) / width;
			risk = (risk - 1) % 9 + 1;

			int riskThroughHere = minRisk2[y][x] + risk;
			if (riskThroughHere < minRisk2[y][x + 1]) {
				//cout << y << "," << (x + 1) << " -> " << riskThroughHere << "\n";
				minRisk2[y][x + 1] = riskThroughHere;
			}
		}
		if (y < height2 - 1) {
			int risk = riskGrid[(y + 1) % height][x % width] + (y + 1) / height + x / width;
			risk = (risk - 1) % 9 + 1;

			int riskThroughHere = minRisk2[y][x] + risk;
			if (riskThroughHere < minRisk2[y + 1][x]) {
				//cout << (y + 1) << "," << x << " -> " << riskThroughHere << "\n";
				minRisk2[y + 1][x] = riskThroughHere;
			}
		}

		// Move to next cell if no earlier cell changed
		lowered.push_back(pos + 1);
		// Move to earliest changed position or next cell
		pos = lowered.front();
	}

	cout << "Lowest total risk (500x500): " << minRisk2[height2 - 1][width2 - 1] << "\n";
}