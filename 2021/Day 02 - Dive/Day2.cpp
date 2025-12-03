#include <iostream>
#include <fstream>
#include <string>
#include "../helpers.cpp"
using namespace std;

void day2() {
    cout << "== Day 2 ==\n";

    // Load file
    ifstream file;
    file.open(getFolder(__FILE__) + "/input.txt");

    // Part 1: final position after series of commands
    string line;
    int x = 0;
    int depth = 0;
    while (file) {
        getline(file, line);
        if (line == "") {
            break;
        }

        // Parse command
        int spacePos = line.find(' ');
        string command = line.substr(0, spacePos);
        int value = stoi(line.substr(spacePos + 1));
        if (command == "forward") {
            x += value;
        }
        else if (command == "down") {
            depth += value;
        }
        else if (command == "up") {
            depth -= value;
        }
        else {
            cerr << "Invalid command " << command << "\n";
        }
    }

    cout << "Part 1: x: " << x << "; depth: " << depth << "; product: " << x * depth << "\n";
    
    // Part 2: final position after series of commands with aim
    file.clear();
    file.seekg(0, file.beg);

    x = 0;
    depth = 0;
    int aim = 0;

    while (file) {
        getline(file, line);
        if (line == "") {
            break;
        }

        // Parse command
        int spacePos = line.find(' ');
        string command = line.substr(0, spacePos);
        int value = stoi(line.substr(spacePos + 1));
        if (command == "forward") {
            x += value;
            depth += aim * value;
        }
        else if (command == "down") {
            aim += value;
        }
        else if (command == "up") {
            aim -= value;
        }
        else {
            cerr << "Invalid command " << command << "\n";
        }
    }

    cout << "Part 2: x: " << x << "; depth: " << depth << "; product: " << x * depth << "\n";
}
