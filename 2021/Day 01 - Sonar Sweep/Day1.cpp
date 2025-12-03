#include <iostream>
#include <fstream>
#include <string>
#include "../helpers.cpp"
using namespace std;

void day1() {
    cout << "== Day 1 ==\n";

    // Load file
    ifstream file;
    file.open(getFolder(__FILE__) + "/input.txt");

    // Part 1: number of times the depth increases between measurements
    string line;
    getline(file, line);
    int lastDepth = stoi(line); // convert string to int
    int thisDepth;
    int increases = 0;

    while (file) {
        getline(file, line);
        if (line == "") {
            break;
        }
        thisDepth = stoi(line);
        if (thisDepth > lastDepth) {
            increases++;
        }
        lastDepth = thisDepth;
    }

    cout << increases << " depth increases!\n";

    // Part 2: number of times the sum of three consecutive measurements increases
    file.clear();
    file.seekg(0, file.beg);
    int depthWindow[3] = { }; // will contain measurements [0,1,2], [3,1,2], [3,4,2]...
    int i = 0;
    int lastSum = 0;
    int thisSum = 0;
    increases = 0;

    while (file) {
        getline(file, line);
        if (line == "") {
            break;
        }

        // Replace value in window & update sum
        thisSum -= depthWindow[i % 3];
        depthWindow[i % 3] = stoi(line);
        thisSum += depthWindow[i % 3];
        
        if (i >= 3 && thisSum > lastSum) {
            increases++;
            /*if (i < 20) {
                cout << "[" << depthWindow[0] << "," << depthWindow[1] << "," << depthWindow[2] << "] ";
                cout << thisSum << (thisSum > lastSum ? " inc" : "") << "\n";
            }*/
        }

        lastSum = thisSum;
        i++;
    }

    cout << increases << " depth increases using 3-window!\n\n";
}
