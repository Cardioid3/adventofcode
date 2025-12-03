#include <iostream>
#include <fstream>
#include <string>
#include <set>
#include "../helpers.cpp"
using namespace std;

void day3() {
    cout << "== Day 3 ==\n";

    // Load file
    ifstream file;
    file.open(getFolder(__FILE__) + "/input.txt");

    // Part 1: Power consumption (most common values for each bit * least common ones)
    string line;
    const int bits = 12;
    int numOnes[bits] = {};
    int total = 0;

    // Count number of ones in each column
    while (file) {
        getline(file, line);
        if (line == "") {
            break;
        }

        for (int i = 0; i < bits; i++) {
            if (line[i] == '1') {
                numOnes[i]++;
            }
        }
        total++;
    }

    // Calculate gamma (most common bits) and epsilon (least common bits)
    // by comparing numOnes with total/2
    int gamma = 0;
    int epsilon = 0;
    for (int i = 0; i < bits; i++) {
        if (2 * numOnes[i] >= total) {
            // More ones than zeros: set 'i'th gamma bit
            gamma += 1 << (bits - i - 1);
        }
        else {
            // More zeros than ones: set 'i'th epsilon bit
            epsilon += 1 << (bits - i - 1);
        }
    }

    cout << "gamma: " << gamma << "; epsilon: " << epsilon << "; " <<
            "power: " << gamma * epsilon << "\n";

    // Part 2: life support rating (number elimination process)
    file.clear();
    file.seekg(0, file.beg);
    
    set<string> oxygen;
    set<string> carbon;
    char mostCommonFirstBit = (2 * numOnes[0] >= total) ? '1' : '0';
    while (file) {
        getline(file, line);
        if (line == "") {
            break;
        }
        if (line[0] == mostCommonFirstBit) {
            oxygen.insert(line);
        }
        else {
            carbon.insert(line);
        }
    }

    // Oxygen: keep numbers if their 'i'th bit equals the most common 'i'th bit
    int i = 1;
    while (oxygen.size() > 1) {
        // Find most common bit
        unsigned int numOnes = 0;
        for (string num : oxygen) {
            if (num[i] == '1') {
                numOnes++;
            }
        }
        char mostCommonBit = (2 * numOnes >= oxygen.size()) ? '1' : '0';

        // Remove non-matching items (iterator syntax necessary to modify in loop)
        set<string>::reverse_iterator it = oxygen.rbegin();
        while (it != oxygen.rend()) {
            string num = *it;
            if (num[i] != mostCommonBit) {
                oxygen.erase(num);
            }
            else {
                ++it;
            }
        }
        i++;
    }

    // Carbon dioxide: keep numbers if their 'i'th bit does not equal the most common 'i'th bit
    i = 1;
    while (carbon.size() > 1) {
        // Find most common bit
        unsigned int numOnes = 0;
        for (string num : carbon) {
            if (num[i] == '1') {
                numOnes++;
            }
        }
        char mostCommonBit = (2 * numOnes >= carbon.size()) ? '1' : '0';

        // Remove non-matching items (iterator syntax necessary to modify in loop)
        set<string>::reverse_iterator it = carbon.rbegin();
        while (it != carbon.rend()) {
            string num = *it;
            if (num[i] == mostCommonBit) {
                carbon.erase(num);
            }
            else {
                ++it;
            }
        }
        i++;
    }

    // Get values from sets & convert from binary
    int oxygenValue = stoi(*oxygen.begin(), nullptr, 2);
    int carbonValue = stoi(*carbon.begin(), nullptr, 2);

    cout << "o2: " << oxygenValue << "; co2: " << carbonValue << "; " <<
            "life: " << oxygenValue * carbonValue << "\n";
}