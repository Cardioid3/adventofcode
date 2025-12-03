#include <algorithm>
#include <array>
#include <assert.h>
#include <fstream>
#include <iostream>
#include <map>
#include <set>
#include <string>
#include <vector>
#include "../helpers.cpp"
using namespace std;

enum class CellType {
	Wall = 0,
	Hall = 1,
	Room = 2,
	Door = 3 // hallway space directly outside room
};

class Cell {
public:
	CellType type = CellType::Wall;
	bool occupied = false;
	char endState = ' ';
	int podIndex = -1;
};

class Pod {
public:
	char type;
	array<int, 2> position;
	int targetColumn;
	Pod(char type, int y, int x) {
		this->type = type;
		this->position = { y, x };
	}
};

class Move {
public:
	int podIndex;
	array<int, 2> posChange = { 0, 0 };
	vector<int> podPositions;
	Move(int podIndex, int dy, int dx) {
		this->podIndex = podIndex;
		this->posChange = { dy, dx };
	}
	void setPositions(vector<int> curPositions) {
		this->podPositions = curPositions;
		this->podPositions[2 * this->podIndex + 0] += this->posChange[0];
		this->podPositions[2 * this->podIndex + 1] += this->posChange[1];
	}
	int distance() {
		return abs(this->posChange[0]) + abs(this->posChange[1]);
	}
	Move inverse() {
		return Move(this->podIndex, -this->posChange[0], -this->posChange[1]);
	}
};

class GameState {
public:
	vector<vector<Cell>> burrow;
	vector<Pod> pods;
	vector<char> podTypes;
	map<char, int> podWeights;
	vector<Move> moves;
	int energySpent = 0;
	int heuristic = 0;

	bool operator<(const GameState& rhs) const noexcept {
		return this->moves.back().podPositions < rhs.moves.back().podPositions;
	}
	bool finished() {
		for (Pod& pod : this->pods) {
			if (this->burrow[pod.position[0]][pod.position[1]].endState != pod.type) {
				return false;
			}
		}
		return true;
	}
	int movePod(Pod& pod, Move m) {
		int curY = pod.position[0]; int newY = curY + m.posChange[0];
		int curX = pod.position[1]; int newX = curX + m.posChange[1];
		pod.position = { newY, newX };
		assert(this->pods[m.podIndex].position == pod.position);
		this->burrow[curY][curX].occupied = false;
		this->burrow[newY][newX].occupied = true;
		this->burrow[curY][curX].podIndex = -1;
		this->burrow[newY][newX].podIndex = m.podIndex;
		return this->podWeights[pod.type] * m.distance();
	}
	void pushMove(Move &m) {
		m.setPositions(this->podPositions());
		Pod& pod = this->pods[m.podIndex];
		int cost = this->movePod(pod, m);
		this->energySpent += cost;
		this->moves.push_back(m);
	}
	Move popMove() {
		assert(this->moves.size() > 0);
		Move& m = this->moves.back();
		Pod& pod = this->pods[m.podIndex];
		int weight = this->movePod(pod, m.inverse());
		this->energySpent -= weight;
		this->moves.pop_back();
		return m;
	}
	vector<int> podPositions() {
		vector<int> pos(2*this->pods.size());
		for (int i = 0; i < this->pods.size(); i++) {
			pos[2 * i + 0] = this->pods[i].position[0];
			pos[2 * i + 1] = this->pods[i].position[1];
		}
		return pos;
	}
	void print() {
		for (vector<Cell>& row : this->burrow) {
			for (Cell& cell : row) {
				cout << (cell.type == CellType::Wall ? '#' :
				         cell.occupied ? this->pods[cell.podIndex].type : '.');
			}
			cout << "\n";
		}
		cout << "\n";
	}
	void calcHeuristic() {
		int h = 0;
		for (Pod& pod : this->pods) {
			// Calculate shortest path to target room
			int podY = pod.position[0]; int podX = pod.position[1];
			int targetX = pod.targetColumn;
			int dx = abs(targetX - podX);
			int dist = 0;

			// Move up into hallway (if not in right column already)
			int y = podY;
			if (dx != 0) {
				while (this->burrow[y][podX].type == CellType::Room) {
					y -= 1;
					dist += 1;
				}
			}
			// Move horizontally and down into the room
			dist += dx;
			while (this->burrow[y][targetX].type != CellType::Room) {
				y += 1;
				dist += 1;
			}

			h += this->podWeights[pod.type] * dist;
		}
		this->heuristic = h;
	}

	bool wrongPodInTargetRoom(Pod& pod) {
		// Check for pods of the wrong type in a pod's target room
		int x = pod.targetColumn;
		for (int y = 0; y < this->burrow.size(); y++) {
			if (this->burrow[y][x].type == CellType::Room && this->burrow[y][x].occupied &&
			    this->pods[this->burrow[y][x].podIndex].type != pod.type) {
				return true;
			}
		}
		return false;
	}

	vector<Move> nextMoves() {
		vector<Move> moves;
		for (int i = 0; i < this->pods.size(); i++) {
			Pod pod = this->pods[i];
			int podY = pod.position[0]; int y = podY;
			int podX = pod.position[1]; int x = podX;
			bool wrongPodInTargetRoom = this->wrongPodInTargetRoom(pod);

			if ((x != pod.targetColumn || wrongPodInTargetRoom) &&
				this->burrow[y][x].type == CellType::Room) {
				// Pod in the wrong room, or with a wrong roommate;
				// try moving into hallway
				do {
					y--;
				} while (!this->burrow[y][x].occupied && this->burrow[y][x].type == CellType::Room);
				if (this->burrow[y][x].occupied) {
					// Path to hallway blocked; no moves
					continue;
				}
				assert(this->burrow[y][x].type == CellType::Door);
				// Move left and right to every unblocked hallway spot
				do {
					x--;
					if (this->burrow[y][x].occupied) { break; }
					if (this->burrow[y][x].type == CellType::Hall) {
						moves.push_back(Move(i, y - podY, x - podX));
					}
				} while (this->burrow[y][x].type != CellType::Wall);
				x = podX;
				do {
					x++;
					if (this->burrow[y][x].occupied) { break; }
					if (this->burrow[y][x].type == CellType::Hall) {
						moves.push_back(Move(i, y - podY, x - podX));
					}
				} while (this->burrow[y][x].type != CellType::Wall);

			}
			else if (!wrongPodInTargetRoom && this->burrow[y][x].type == CellType::Hall) {
				// In hallway, and target room is free;
				// try moving into room

				// Move horizontally to the right column
				int roomDir = pod.targetColumn >= x ? 1 : -1;
				do {
					x += roomDir;
				} while (!this->burrow[y][x].occupied && x != pod.targetColumn);
				if (this->burrow[y][x].occupied) {
					// Path to room blocked; no moves
					continue;
				}

				// Move as far into the room as possible
				while (!(this->burrow[y + 1][x].occupied || this->burrow[y + 1][x].type == CellType::Wall)) {
					y++;
				}
				if (this->burrow[y][x].type != CellType::Room) {
					// Top cell of room blocked (shouldn't be able to happen)
					cerr << "Pod can't move into the right room\n";
					this->print();
					continue;
				}
				moves.push_back(Move(i, y - podY, x - podX));
			}
		}
		return moves;
	}
};

bool compareEnergy(const GameState& lhs, const GameState& rhs) {
	return lhs.energySpent < rhs.energySpent;
}

bool compareCost(const GameState& lhs, const GameState& rhs) {
	// Compare by lower total cost, then by higher energy
	int costDiff = (lhs.energySpent + lhs.heuristic) - (rhs.energySpent + rhs.heuristic);
	return costDiff < 0 || (costDiff == 0 && (lhs.energySpent > rhs.energySpent));
}

bool bruteForce(GameState& state) {
	// Recursive brute force algorithm to find a (not necessarily optimal) solution
	// cout << "Moves: " << state.moves.size() << "\n";
	for (Move& move : state.nextMoves()) {
		if (state.moves.size() == 0) {
			cout << "Trying starting move: pod " << move.podIndex << " ("
			     << state.pods[move.podIndex].type << ") to hallway cell "
			     << (state.pods[move.podIndex].position[1] + move.posChange[1]) << "\n";
		}
		state.pushMove(move);
		if (state.finished()) {
			cout << "Finished!\n";
			return true;
		}
		bool finished = bruteForce(state);
		if (finished) { return true; }
		state.popMove();
	}
	if (state.moves.size() == 0) {
		cerr << "No solution found";
	}
	return false;
}

GameState astar(GameState startState) {
	// Run A* to solve the game with minimal cost; return the end state
	set<GameState> openList = { startState }; // Sorted by array of pod positions to avoid duplicate states
	set<vector<int>> closedList; // Keep previous positions to avoid returning to previously processed states
	int iters = 0;
	while (true) {
		iters++;
		if (openList.size() == 0) {
			cerr << "No solution found";
			return startState;
		}
		set<GameState>::iterator lowestEnergyPos = min_element(openList.begin(), openList.end(), compareCost);
		GameState lowestEnergyGame = *lowestEnergyPos;
		if (iters % 100 == 0) {
			cout << "Lowest cost: " << (lowestEnergyGame.energySpent + lowestEnergyGame.heuristic)
				<< " after " << lowestEnergyGame.moves.size() << " moves"
				<< " (energy: " << lowestEnergyGame.energySpent << ", "
				<< " queue size: " << openList.size() << ")\n";
		}
		if (lowestEnergyGame.finished()) {
			return lowestEnergyGame;
		}
		if (lowestEnergyGame.moves.size() > 0) {
			closedList.insert(lowestEnergyGame.moves.back().podPositions);
		}
		openList.erase(lowestEnergyPos);

		// Add states applying each possible move to this state
		for (Move& move : lowestEnergyGame.nextMoves()) {
			GameState nextGameState = lowestEnergyGame;
			nextGameState.pushMove(move);
			nextGameState.calcHeuristic();
			// If this game state was previously removed from the open list,
			// it can't have a lower cost now
			if (closedList.find(move.podPositions) != closedList.end()) {
				continue;
			}
			// Check if a state with the same pod positions is in the queue;
			// if so, only keep the lower-cost one
			set<GameState>::iterator samePositions = openList.find(nextGameState);
			if (samePositions != openList.end()) {
				if (compareEnergy(nextGameState, *samePositions)) {
					// New state has lower energy; replace
					openList.erase(samePositions);
					openList.insert(nextGameState);
				}
				// else, don't add new state
			}
			else {
				// No conflict; add normally
				openList.insert(nextGameState);
			}
		}
	}
}

void day23() {
	cout << "== Day 23 ==\n";

	// Pod types/weights & game states
	GameState gameStart;
	gameStart.podTypes = { 'A', 'B', 'C', 'D' };
	int weight = 1;
	for (char type : gameStart.podTypes) {
		gameStart.podWeights[type] = weight;
		weight *= 10;
	}

	// Load file
	ifstream file;
	file.open(getFolder(__FILE__) + "/input.txt");

	// Parse file for burrow map & pods
	string line;
	int y = 0; int x = 0;
	map<char, int> podTargetColumns;
	while (getline(file, line)) {
		vector<Cell> burrowRow;
		char podSlot = 'A'; // Assign final room positions A,B,C,D in order
		x = 0;
		for (char c : line) {
			Cell burrowCell;
			switch (c) {
			case '#': case ' ':
				burrowCell.type = CellType::Wall;
				break;
			case '.':
				burrowCell.type = CellType::Hall;
				break;
			default: // letter: room with new pod
				assert(gameStart.podWeights.count(c));
				gameStart.pods.push_back(Pod(c, y, x));
				burrowCell.type = CellType::Room;
				burrowCell.occupied = true;
				burrowCell.podIndex = gameStart.pods.size() - 1;
				burrowCell.endState = podSlot;
				podTargetColumns[podSlot] = x;
				podSlot++;
				break;
			}
			burrowRow.push_back(burrowCell);

			if (y > 0 && burrowRow[x].type == CellType::Room &&
				gameStart.burrow[y - 1][x].type == CellType::Hall) {
				// Mark no-stopping space directly above room
				gameStart.burrow[y - 1][x].type = CellType::Door;
			}
			x++;
		}
		gameStart.burrow.push_back(burrowRow);
		y++;
	}
	for (Pod& pod : gameStart.pods) {
		pod.targetColumn = podTargetColumns[pod.type];
	}

	// Part 1: Find lowest-cost sequence of moves using A*
	GameState gameEnd = astar(gameStart);
	cout << "Minimum total energy for small game: " << gameEnd.energySpent << "\n";

	// Part 2: same, but with two more rows of room
	array<char, 8> newPods = { 'D', 'C', 'B', 'A', 'D', 'B', 'A', 'C' };
	int rowToCopy = 2;
	int numCopies = 2;
	// Shift pods in the last row two rows down
	for (Pod& pod : gameStart.pods) {
		if (pod.position[0] > rowToCopy) {
			pod.position[0] += numCopies;
		}
	}
	// Find row 2 and insert two copies of it
	vector<vector<Cell>>::iterator it = gameStart.burrow.begin();
	y = 0;
	while (y < rowToCopy) { it++; y++; }
	vector<Cell> copyRow = *it;
	it = gameStart.burrow.insert(it, numCopies, copyRow);
	// Add the new pods to rows 3 and 4 and update occupancy
	it++; y++;
	int newPodIdx = 0;
	while (y <= rowToCopy + numCopies) {
		vector<Cell>& row = *it;
		for (x = 0; x < row.size(); x++) {
			Cell& cell = row[x];
			if (cell.type == CellType::Room) {
				gameStart.pods.push_back(Pod(newPods[newPodIdx], y, x));
				Pod& pod = gameStart.pods.back();
				pod.targetColumn = podTargetColumns[pod.type];
				cell.podIndex = gameStart.pods.size() - 1;
				newPodIdx++;
			}
		}
		it++; y++;
	}

	// GameState game = gameStart;
	// bruteForce(game);
	GameState game = astar(gameStart);

	// Replay the winning moves
	vector<Move> moves = game.moves;
	game = gameStart;
	game.print();
	for (Move& move : moves) {
		game.pushMove(move);
		game.print();
	}

	cout << "Minimum total energy for large game: " << game.energySpent << "\n";
}
