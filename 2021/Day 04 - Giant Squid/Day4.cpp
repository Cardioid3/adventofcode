#include <iostream>
#include <fstream>
#include <string>
#include <sstream>
#include <vector>
#include "../helpers.cpp"
using namespace std;

const int boardHeight = 5;
const int boardWidth = 5;

class Board {
public:
    int index;
    int numbers[boardHeight][boardWidth] = { 0 };
    bool checked[boardHeight][boardWidth] = { 0 };
    bool bingo = false;
    // compare function necessary for set
    bool operator<(const Board& rhs) const noexcept {
        return this->index < rhs.index;
    }
    // print board to screen
    void print() {
        for (int row = 0; row < boardHeight; row++) {
            for (int col = 0; col < boardWidth; col++) {
                string num = to_string(this->numbers[row][col]);
                if (num.length() == 1) { // pad
                    num = " " + num;
                }
                if (this->checked[row][col]) {
                    cout << "(" << num << ") ";
                }
                else {
                    cout << " " << num << "  ";
                }
            }
            cout << "\n";
        }
    }
    // check for number and return true if bingo
    bool check(int number) {
        for (int row = 0; row < boardHeight; row++) {
            for (int col = 0; col < boardWidth; col++) {
                if (this->numbers[row][col] == number) {
                    this->checked[row][col] = true;
                    // check for full column or row
                    bool colBingo = true;
                    for (int i = 1; i < boardHeight; i++) {
                        if (!this->checked[(row + i) % boardHeight][col]) {
                            colBingo = false; break;
                        }
                    }
                    if (colBingo) { return true; }
                    bool rowBingo = true;
                    for (int j = 1; j < boardWidth; j++) {
                        if (!this->checked[row][(col + j) % boardWidth]) {
                            rowBingo = false; break;
                        }
                    }
                    if (rowBingo) { return true; }
                }
            }
        }
        return false;
    }
    // sum of unmarked numbers
    int score() {
        int score = 0;
        for (int row = 0; row < boardHeight; row++) {
            for (int col = 0; col < boardWidth; col++) {
                if (!this->checked[row][col]) {
                    score += this->numbers[row][col];
                }
            }
        }
        return score;
    }
};

void day4() {
    cout << "== Day 4 ==\n";

    // Load file
    ifstream file;
    file.open(getFolder(__FILE__) + "/input.txt");

    // Part 1: find winning bingo board & its score
    string line;
    getline(file, line);

    // First line = drawn numbers
    string drawn = line;

    // Rest of file = boards
    vector<Board> boards;
    int boardIndex = 0;
    while (file) {
        // Empty lines between boards
        do {
            getline(file, line);
        } while (file && line == "");
        if (!file) {
            break;
        }

        // Fill board
        Board currentBoard;
        currentBoard.index = boardIndex;
        boardIndex++;

        int row = 0;
        do {
            // Parse row
            stringstream lineStream(line);
            string num;
            int col = 0;
            while (getline(lineStream, num, ' ')) {
                if (num != "") {
                    currentBoard.numbers[row][col] = stoi(num);
                    col++;
                }
            }
            getline(file, line);
            row++;
        } while (file && line != "");

        boards.push_back(currentBoard);
    }

    // Draw numbers & update boards until there is a bingo
    stringstream drawStream(drawn);
    string num;
    bool bingo = false;
    Board winningBoard;
    int lastNumber = -1;
    while (getline(drawStream, num, ',')) {
        int value = stoi(num);
        for (Board &board : boards) {
            bingo = board.check(value);
            if (bingo) {
                board.bingo = true;
                if (lastNumber < 0) {
                    winningBoard = board;
                    lastNumber = value;
                }
            }
        }
        if (bingo) {
            break;
        }
    }

    if (bingo) {
        int score = lastNumber * winningBoard.score();
        cout << "Winning board: " << winningBoard.index << "!\n";
        winningBoard.print();
        cout << "Final score: " << score << "\n\n";
    }
    else {
        cout << "No bingo!\n";
    }

    // Part 2: find last-completed bingo board & its score
    int numBoards = boards.size();
    int numBingoes = bingo ? 1 : 0;
    Board lastBingo;

    // Continue where the last while loop was broken off
    lastNumber = -1;
    while (getline(drawStream, num, ',')) {
        int value = stoi(num);
        for (Board& board : boards) {
            bingo = board.check(value);
            if (bingo && !board.bingo) {
                board.bingo = true;
                numBingoes++;
                lastBingo = board;
                lastNumber = value;
            }
        }
    }

    cout << numBingoes << "/" << numBoards << " boards completed, the last is #"
         << lastBingo.index << ":\n";
    int score = lastNumber * lastBingo.score();
    lastBingo.print();
    cout << "Final score: " << score << "\n";
}