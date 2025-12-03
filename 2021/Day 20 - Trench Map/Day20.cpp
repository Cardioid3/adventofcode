#include <fstream>
#include <iostream>
#include <string>
#include <vector>
#include "../helpers.cpp"
using namespace std;

void day20() {
	cout << "== Day 20 ==\n";

	// Load file
	ifstream file;
	file.open(getFolder(__FILE__) + "/input.txt");
	string line;

	// First line: binary image convolution map giving
	// new centre value for each 9-pixel window
	int nineBits = 1 << 9;
	vector<bool> convMap(nineBits);
	getline(file, line);
	for (int i = 0; i < nineBits; i++) {
		char c = line[i];
		convMap[i] = (c == '#');
	}
	getline(file, line); // Empty line

	// Remainder of file: input image
	vector<vector<bool>> image;
	//cout << "Input image:\n";
	while (getline(file, line)) {
		vector<bool> row;
		for (char c : line) {
			row.push_back(c == '#');
			//cout << c;
		}
		image.push_back(row);
		//cout << "\n";
	}

	// apply convolution twice (Part 1) and 50 times (Part 2) and count ones
	int steps1 = 2;
	int steps2 = 50;
	int numOnes;
	bool surrounding = false;
	for (int step = 0; step < steps2; step++) {
		// Padding with zeros increases the size by 2
		int height = image.size();
		int width = image[0].size();
		int newHeight = height + 2;
		int newWidth = width + 2;
		vector<vector<bool>> newImage(newHeight, vector<bool>(newWidth, false));

		numOnes = 0;
		//cout << "\nStep " << step << " (" << newHeight << "x" << newWidth << "):\n";
		for (int i = 0; i < newHeight; i++) {
			for (int j = 0; j < newWidth; j++) {
				// Concatenate binary values of the 9-window around
				// (i-1, j-1) in the original image
				int windowValue = 0;
				for (int ii = i - 2; ii <= i; ii++) {
					for (int jj = j - 2; jj <= j; jj++) {
						windowValue = windowValue << 1;
						// Check if neighbouring pixel is in range of original image
						if (ii >= 0 && ii < height &&
							jj >= 0 && jj < width) {
							windowValue += image[ii][jj];
						}
						else {
							windowValue += surrounding;
						}
					}
				}
				// Search new value in map
				bool newValue = convMap[windowValue];
				newImage[i][j] = newValue;
				numOnes += newValue;
				//cout << (newValue ? "#" : ".");
			}
			//cout << "\n";
		}
		image = newImage;

		// The infinite surroundings may flip depending on convMap[0] and convMap[511]
		surrounding = convMap[(nineBits - 1) * surrounding];

		if (step == steps1 - 1) {
			cout << "Number of ones after " << steps1 << " steps: " << numOnes << "\n";
		}
		else if (step == steps2 - 1) {
			cout << "Number of ones after " << steps2 << " steps: " << numOnes << "\n";
		}
	}

}