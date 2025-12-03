#include <iostream>
#include <fstream>
#include <sstream>
#include <stdlib.h>
#include <string>
#include "../helpers.cpp"
using namespace std;

void day7() {
	cout << "== Day 7 ==\n";

    // Load file
    ifstream file;
    file.open(getFolder(__FILE__) + "/input.txt");
    string line;
    getline(file, line);
    const int xMax = 1892;

    // Part 1: horizontal position with the smallest sum of deviations (linear)
    stringstream positions(line);
    string x;
    int devs[xMax] = { 0 };
    while (getline(positions, x, ',')) {
        int xInt = stoi(x);
        for (int i = 0; i < xMax; i++) {
            devs[i] += abs(xInt - i);
        }
    }

    // Find minimum
    int minPos = 0;
    int minDev = devs[0];
    for (int i = 1; i < xMax; i++) {
        if (devs[i] < minDev) {
            minPos = i;
            minDev = devs[i];
        }
    }
    cout << "Optimal position for linear fuel cost: " << minPos << "; minimum cost: " << minDev << "\n";

    // Part 2: horizontal position with the smallest sum of deviations (triangular)
    positions.clear();
    positions.seekg(0, positions.beg);
    int devsTri[xMax] = { 0 };
    while (getline(positions, x, ',')) {
        int xInt = stoi(x);
        for (int i = 0; i < xMax; i++) {
            int dev = abs(xInt - i);
            // Fuel cost corresponds to triangular numbers
            devsTri[i] += dev * (dev + 1) / 2;
        }
    }

    // Find minimum
    minPos = 0;
    minDev = devsTri[0];
    for (int i = 1; i < xMax; i++) {
        if (devsTri[i] < minDev) {
            minPos = i;
            minDev = devsTri[i];
        }
    }
    cout << "Optimal position for triangular fuel cost: " << minPos << "; minimum cost: " << minDev << "\n";

}