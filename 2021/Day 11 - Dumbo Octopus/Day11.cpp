#include <iostream>
#include <fstream>
#include <set>
#include <string>
#include <vector>
#include "../helpers.cpp"
using namespace std;

void day11() {
	cout << "== Day 11 ==\n";

	// Load file
	ifstream file;
	file.open(getFolder(__FILE__) + "/input.txt");

	// Fill grid of energy levels
	string line;
	vector<vector<int>> energy;
	while (getline(file, line)) {
		vector<int> eLine;
		for (char c : line) {
			eLine.push_back(c - '0');
		}
		energy.push_back(eLine);
	}
	int height = energy.size();
	int width = energy[0].size();
	int eFlash = 10;

	// Part 1: number of flashes after 100 iterations
	// Part 2: first iteration in which all octopuses flash simultaneously
	int numSteps = 100;
	int step = 0;
	int numFlashes = 0;
	int stepFlashes = 0;
	while (step < numSteps || stepFlashes < width * height) {
		set<pair<int, int>> flashQueue;
		stepFlashes = 0;
		// Increment all energy levels
		for (int y = 0; y < height; y++) {
			for (int x = 0; x < width; x++) {
				energy[y][x]++;
				if (energy[y][x] >= eFlash) {
					flashQueue.insert({ y, x });
				}
			}
		}
		// Octopuses over level 9 flash and increment the energy of their 8-neighbours
		while (flashQueue.size() > 0) {
			pair<int, int> yx = *flashQueue.begin();
			flashQueue.erase(yx);
			int y = yx.first;
			int x = yx.second;

			stepFlashes++;
			energy[y][x] = 0;
			for (int yn = max(y - 1, 0); yn <= min(y + 1, height - 1); yn++) {
				for (int xn = max(x - 1, 0); xn <= min(x + 1, width - 1); xn++) {
					if (energy[yn][xn] > 0) {
						// Neighbour hasn't already flashed this step
						energy[yn][xn]++;
						if (energy[yn][xn] >= eFlash) {
							flashQueue.insert({ yn, xn });
						}
					}
				}
			}
		}

		step++;
		if (step == numSteps) {
			cout << "Total number of flashes after " << numSteps << " steps: " << numFlashes << "\n";
		}

		if (stepFlashes == width * height) {
			cout << "All octopuses flashed at step " << step << "!\n";
		}
		numFlashes += stepFlashes;
	}
}