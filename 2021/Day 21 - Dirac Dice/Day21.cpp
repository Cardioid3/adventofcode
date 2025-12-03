#include <algorithm>
#include <assert.h>
#include <fstream>
#include <iostream>
#include <map>
#include <regex>
#include <string>
#include <vector>
#include "../helpers.cpp"
using namespace std;
using CountValue = unsigned long long int;
using GameState = vector<int>;//int[4];

template <typename K, typename V, typename... Args>
void addCount(map<K, V, Args...> &m, K key, V value) { //, less<K>, allocator<pair<const K, V>>
	// https://stackoverflow.com/questions/2333728/stdmap-default-value
	typename map<K, V, Args...>::iterator it = m.find(key);
	if (it == m.end()) {
		// New value
		m.insert(pair<K, V>(key, value));
	}
	else {
		// Increment value
		it->second += value;
	}
}

void day21() {
	cout << "== Day 21 ==\n";

	// Load file
	ifstream file;
	file.open(getFolder(__FILE__) + "/input.txt");

	// Get player positions from file
	vector<int> playerStart;
	regex pattern("Player \\d+ starting position: (\\d+)");
	smatch matches;
	string line;
	while (getline(file, line)) {
		bool match = regex_match(line, matches, pattern);
		if (!match) {
			cerr << "Unmatched line " << line << "\n";
			continue;
		}
		int pos = stoi(matches[1]);
		playerStart.push_back(pos);
	}
	vector<int> playerPos = playerStart;

	// Part 1: product of losing player's score and number of die rolls
	int boardSize = 10;
	int winningScore = 1000;
	int numPlayers = playerPos.size();
	vector<int> playerScore(numPlayers, 0);
	int dicePerTurn = 3;
	int dieSize = 100;

	int highestScore = 0;
	int dieRolls = 0;
	int lastRoll = 0;
	int playerTurn = 0;

	while (highestScore < winningScore) {
		// Current player rolls lastRoll, lastRoll+1, lastRoll+2
		int roll = 0;
		for (int i = 0; i < dicePerTurn; i++) {
			// Die increments each roll, wrapping to 1 after 100
			lastRoll = lastRoll % dieSize + 1;
			roll += lastRoll;
			dieRolls++;
		}
		// Move by 'roll' spaces clockwise and add new position to score
		playerPos[playerTurn] = (playerPos[playerTurn] + roll - 1) % boardSize + 1;
		playerScore[playerTurn] += playerPos[playerTurn];
		if (playerScore[playerTurn] > highestScore) {
			highestScore = playerScore[playerTurn];
		}
		//cout << "Player " << playerTurn << " rolls " << roll
		//     << " and moves to " << playerPos[playerTurn]
		//     << " (total: " << playerScore[playerTurn] << ")\n";
		playerTurn = (playerTurn + 1) % numPlayers;
	}

	// Find lowest score
	int lowestScore = highestScore;
	for (int score : playerScore) {
		lowestScore = min(lowestScore, score);
	}
	cout << "Scores with 100-sided die: " << highestScore << " vs " << lowestScore << " after "
	     << dieRolls << " rolls (product: " << (lowestScore * dieRolls) << ")\n";

	// Part 2: number of winning universes for each player
	assert(numPlayers == 2);
	winningScore = 21;
	dieSize = 3;
	CountValue playerWins[2] = { 0 };

	// Count possible sums of 3 dice rolls per turn
	map<int, CountValue> diceValues;
	addCount(diceValues, 0, CountValue(1));
	for (int rolls = 0; rolls < dicePerTurn; rolls++) {
		map<int, CountValue> nextRollValues;
		for (const pair<int, CountValue> &values : diceValues) {
			int value = values.first;
			CountValue count = values.second;
			for (int rolled = 1; rolled <= dieSize; rolled++) {
				addCount(nextRollValues, value + rolled, count);
			}
		}

		diceValues = nextRollValues;
	}
	cout << "\n3-sided dice values: ";
	for (const pair<int, CountValue> &values : diceValues) {
		cout << values.first << ":" << values.second << " ";
	}
	cout << "\n";

	// Keep track of the number of occurrences of each possible game state
	// {pos1, pos2, score1, score2}
	map<GameState, CountValue> turnStates;
	GameState startState = { playerStart[0], playerStart[1], 0, 0 };
	addCount(turnStates, startState, CountValue(1));
	CountValue activeGames = 1;
	playerTurn = 0;

	while (activeGames > 0) {
		map<GameState, CountValue> nextStates;
		int highestScore = 0;
		for (pair<const GameState, CountValue> state : turnStates) {
			int positions[2] = { state.first[0], state.first[1] };
			int scores[2] = { state.first[2], state.first[3] };
			CountValue stateCount = state.second;
			activeGames -= stateCount;

			// Add each possible sum of 3 die rolls with the correct weights
			for (const pair<int, CountValue> &dice : diceValues) {
				int roll = dice.first;
				CountValue rollCount = dice.second;
				int newPositions[2] = { positions[0], positions[1] };
				int newScores[2] = { scores[0], scores[1] };
				newPositions[playerTurn] = (positions[playerTurn] + roll - 1) % boardSize + 1;
				newScores[playerTurn] += newPositions[playerTurn];

				if (newScores[playerTurn] >= winningScore) {
					// Player wins; don't add new states
					playerWins[playerTurn] += rollCount * stateCount;
					//cout << "Player " << playerTurn << " wins " << (rollCount * stateCount)
					//     << " games with " << newScores[playerTurn] << " points!\n";
				}
				else {
					GameState newState = { newPositions[0], newPositions[1],
					                       newScores[0], newScores[1] };
					addCount(nextStates, newState, rollCount * stateCount);
					activeGames += rollCount * stateCount;
					highestScore = max(max(highestScore, newScores[0]), newScores[1]);
				}
			}
		}

		cout << "Active games after player " << playerTurn << "'s turn: " << activeGames << "\n";
		playerTurn = (playerTurn + 1) % numPlayers;
		turnStates = nextStates;
	}

	CountValue winningCount = max(playerWins[0], playerWins[1]);
	CountValue losingCount = min(playerWins[0], playerWins[1]);
	cout << "Winning universes with 3-sided die: " << winningCount
	     << "; losing universes: " << losingCount << "\n";
}