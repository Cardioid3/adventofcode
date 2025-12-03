#include <algorithm>
#include <fstream>
#include <iostream>
#include <regex>
#include <stdlib.h>
#include <string>
#include "../helpers.cpp"
using namespace std;

bool launch(int velX, int velY, int targetX1, int targetX2, int targetY1, int targetY2, int& maxY) {
	int posX = 0; int posY = 0;
	maxY = posY;

	bool hitTarget = false;
	while (true) {
		hitTarget = posX >= targetX1 && posX <= targetX2 &&
			posY >= targetY1 && posY <= targetY2;
		if (hitTarget || (posY < targetY1 && velY < 0)) {
			// Target hit, or no longer able to hit
			break;
		}

		// Update position & velocity
		posX += velX; posY += velY;
		velX -= (velX > 0 ? 1 : velX == 0 ? 0 : -1);
		velY -= 1;
		if (posY > maxY) { maxY = posY; }
	}
	return hitTarget;
}

void day17() {
	cout << "== Day 17 ==\n";

	// Load file
	ifstream file;
	file.open(getFolder(__FILE__) + "/input.txt");
	
	// Parse target area
	string line;
	getline(file, line);
	regex pattern(".*?x=(\\-?\\d+)\\.\\.(\\-?\\d+), y=(\\-?\\d+)\\.\\.(\\-?\\d+)");
	smatch matches;
	bool match = regex_match(line, matches, pattern);
	if (!match) {
		cerr << "Parsing target failed\n";
		return;
	}
	int targetX1 = stoi(matches[1]); int targetX2 = stoi(matches[2]);
	int targetY1 = stoi(matches[3]); int targetY2 = stoi(matches[4]);

	// Part 1: find initial velocity for trajectory with highest Y
	// Part 2: find number of hitting trajectories
	int maxMaxY = 0;
	int numHits = 0;
	int xDir = targetX1 > 0 ? 1 : -1; // target to the left or right?
	// Range of possible velocity values that might hit target
	int xVelMax = max(abs(targetX1), abs(targetX2));
	int yVelMin = -max(abs(targetY1), abs(targetY2));
	int yVelMax = max(abs(targetY1), abs(targetY2));
	for (int xVel = 0; xVel <= xVelMax; xVel++) {
		for (int yVel = yVelMin; yVel <= yVelMax; yVel++) {
			int maxY;
			bool hit = launch(xDir * xVel, yVel, targetX1, targetX2, targetY1, targetY2, maxY);
			if (hit) {
				numHits++;
				if (maxY > maxMaxY) {
					maxMaxY = maxY;
				}
			}
		}
	}
	cout << "Largest Y value: " << maxMaxY << "\n";
	cout << "Number of successful trajectories: " << numHits << "\n";
}