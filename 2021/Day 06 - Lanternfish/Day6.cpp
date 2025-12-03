#include <iostream>
#include <fstream>
#include <sstream>
#include <string>
#include "../helpers.cpp"
using namespace std;
// Integer data type to use throughout (numbers get too big for int)
using TimerValue = unsigned long long int;

template <typename T>
void printArray(T arr[], int arrSize) {
    if (arrSize > 0) {
        cout << "[" << arr[0];
        for (int i = 1; i < arrSize; i++) {
            cout << ", " << arr[i];
        }
        cout << "]\n";
    };
}

void day6() {
	cout << "== Day 6 ==\n";

    // Load file
    ifstream file;
    file.open(getFolder(__FILE__) + "/input.txt");

    // Part 1: number of lanternfish after 80 days
    int numDays = 80;

    // Keep track of number of fish with each timer value
    const int resetTimer = 6;
    const int birthTimer = 8;
    const int numValues = birthTimer + 1;
    TimerValue timers[numValues] = { 0 };

    // Get starting values from file
    string line;
    getline(file, line);
    stringstream values(line);

    string value;
    while (getline(values, value, ',')) {
        timers[stoi(value)]++;
    }
    cout << "Starting timers: ";
    printArray(timers, numValues);

    for (int day = 0; day < numDays; day++) {
        TimerValue num0s = timers[0];
        // Decrement timers
        for (int i = 1; i < numValues; i++) {
            timers[i - 1] = timers[i];
        }
        // 0s wrap around to 6 and create a child with value 8
        timers[resetTimer] += num0s;
        timers[birthTimer] = num0s;
    }

    // Calculate total
    TimerValue numFish = 0;
    for (int value = 0; value < numValues; value++) {
        numFish += timers[value];
    }

    cout << "Final timers: ";
    printArray(timers, numValues);
    cout << "Lanternfish after " << numDays << " days: " << numFish << "\n";

    // Part 2: number of lanternfish after 256 days
    int numDays2 = 256;

    // Run for another 176 days
    for (int day = numDays; day < numDays2; day++) {
        TimerValue num0s = timers[0];
        // Decrement timers
        for (int i = 1; i < numValues; i++) {
            timers[i - 1] = timers[i];
        }
        // 0s wrap around to 6 and create a child with value 8
        timers[resetTimer] += num0s;
        timers[birthTimer] = num0s;
    }

    // Calculate total
    numFish = 0;
    for (int value = 0; value < numValues; value++) {
        numFish += timers[value];
    }

    cout << "Final timers: ";
    printArray(timers, numValues);
    cout << "Lanternfish after " << numDays2 << " days: " << numFish << "\n";
}