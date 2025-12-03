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
	//Pod* pod = nullptr;
	int podIndex = -1;
};

class Pod {
public:
	char type;
	array<int, 2> position;
	Pod(char type, int y, int x) {
		this->type = type;
		this->position = { y, x };
	}
};

class Move {
public:
	int podIndex;
	int dirIndex;
	array<int, 2> posChange = { 0, 0 };
	vector<int> podPositions;
	Move(int podIndex, int dirIndex) {
		this->podIndex = podIndex;
		this->dirIndex = dirIndex;
		// 0=up, 1=right, 2=down, 3=left
		this->posChange[dirIndex % 2] = (dirIndex == 1 || dirIndex == 2) ? 1 : -1;
	}
	void setPositions(vector<int> curPositions) {
		this->podPositions = curPositions;
		this->podPositions[2 * this->podIndex + 0] += this->posChange[0];
		this->podPositions[2 * this->podIndex + 1] += this->posChange[1];
	}
	Move next() {
		int dir = this->dirIndex + 1;
		return Move(this->podIndex + dir / 4, dir % 4);
	}
	Move inverse() {
		int dir = (this->dirIndex + 2) % 4;
		return Move(this->podIndex, dir);
	}
};

class GameState {
public:
	vector<vector<Cell>> burrow;
	vector<Pod> pods;
	vector<char> podTypes;
	map<char, int> podWeights;
	map<char, int> podTargetColumns;
	vector<Move> moves;
	int energySpent = 0;
	int heuristic = 0;

	bool operator<(const GameState& rhs) const noexcept {
		//return this->energySpent < rhs.energySpent;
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
		//this->burrow[curY][curX].pod = nullptr;
		//this->burrow[newY][newX].pod = &pod;
		this->burrow[curY][curX].podIndex = -1;
		this->burrow[newY][newX].podIndex = m.podIndex;
		return this->podWeights[pod.type];
	}
	void pushMove(Move &m) {
		m.setPositions(this->podPositions());
		Pod& pod = this->pods[m.podIndex];
		int weight = this->movePod(pod, m);
		this->energySpent += weight;
		this->moves.push_back(m);
		//cout << "Moved pod " << m.podIndex << " (" << this->pods[m.podIndex].type
		//     << ") in direction " << m.dirIndex << " (total cost: " << this->energySpent << ")\n";
	}
	Move popMove() {
		assert(this->moves.size() > 0);
		Move& m = this->moves.back();
		Pod& pod = this->pods[m.podIndex];
		int weight = this->movePod(pod, m.inverse());
		this->energySpent -= weight;
		this->moves.pop_back();
		//cout << "Undid move of pod " << m.podIndex << " (" << this->pods[m.podIndex].type
		//     << ") (total cost: " << this->energySpent << ")\n";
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
			int targetX = this->podTargetColumns[pod.type];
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
};

bool movePossible(GameState& game, Move& move) {
	Pod& pod = game.pods[move.podIndex];
	int curY = pod.position[0];
	int curX = pod.position[1];
	int newY = curY + move.posChange[0];
	int newX = curX + move.posChange[1];
	Cell curCell = game.burrow[curY][curX];
	Cell newCell = game.burrow[newY][newX];

	// Nonexistent or occupied space
	if (newCell.type == CellType::Wall || newCell.occupied) {
		return false;
	}
	// No moving into the wrong room, or into a room with a wrong pod
	if (curCell.type == CellType::Door && newCell.type == CellType::Room) {
		if (game.burrow[newY][newX].endState != pod.type) {
			return false;
		}
		int y = newY;
		while (game.burrow[y][newX].type == CellType::Room) {
			if (game.burrow[y][newX].occupied &&
			    game.pods[game.burrow[y][newX].podIndex].type != game.burrow[y][newX].endState) {
				//game.burrow[y][newX].pod->type
				return false;
			}
			y++;
		}
	}
	if (game.moves.size() > 0) {
		// No leaving a pod on a door while moving another
		Move& lastMove = game.moves.back();
		int lastMoveY = game.pods[lastMove.podIndex].position[0];
		int lastMoveX = game.pods[lastMove.podIndex].position[1];
		if (lastMove.podIndex != move.podIndex &&
			game.burrow[lastMoveY][lastMoveX].type == CellType::Door) {
			return false;
		}
		// Hallway pods can't be moved from standstill unless the path to its room is free
		if (lastMove.podIndex != move.podIndex &&
		    curCell.type == CellType::Hall) {
			int roomX = game.podTargetColumns[pod.type];
			/*int roomX = 0;
			while (game.burrow[curY + 1][roomX].endState != pod.type) {
				roomX++;
			}*/
			int roomDir = roomX >= curX ? 1 : -1;
			for (int x = curX; x != roomX; x += roomDir) {
				if (game.burrow[curY][x + roomDir].occupied) {
					return false;
				}
			}
			if (game.burrow[curY + 1][roomX].occupied) {
				return false;
			}
		}
		// Skip the move if it directly undoes the previous move
		if (lastMove.podIndex == move.podIndex &&
			lastMove.posChange[0] + move.posChange[0] == 0 &&
			lastMove.posChange[1] + move.posChange[1] == 0) {
			return false;
		}
	}
	// Don't move if the pod is already in the right room
	// (unless the spaces below are empty or have a wrong pod)
	if (curCell.type == CellType::Room && pod.type == curCell.endState) {
		int y = curY + 1;
		bool correct = true;
		while (game.burrow[y][curX].type != CellType::Wall) {
			if (!game.burrow[y][curX].occupied ||
			    game.pods[game.burrow[y][curX].podIndex].type != game.burrow[y][curX].endState) {
				correct = false;
				break;
			}
			y++;
		}
		if (correct) {
			return false;
		}
	}
	// Skip moves that return the burrow to an earlier state
	move.setPositions(game.podPositions());
	for (Move m : game.moves) {
		if (move.podPositions == m.podPositions) {
			return false;
		}
	}
	return true;
}

bool compareEnergy(const GameState& lhs, const GameState& rhs) {
	return lhs.energySpent < rhs.energySpent;
}

bool compareCost(const GameState& lhs, const GameState& rhs) {
	// Compare by lower total cost, then by higher energy
	int costDiff = (lhs.energySpent + lhs.heuristic) - (rhs.energySpent + rhs.heuristic);
	return costDiff < 0 || (costDiff == 0 && (lhs.energySpent > rhs.energySpent));
}

void day23() {
	cout << "== Day 23 ==\n";

	// Pod types/weights & game states
	GameState game;
	game.podTypes = { 'A', 'B', 'C', 'D' };
	int weight = 1;
	for (char type : game.podTypes) {
		game.podWeights[type] = weight;
		weight *= 10;
	}

	// Load file
	ifstream file;
	file.open(getFolder(__FILE__) + "/input.txt");

	// Parse file for burrow map & pods
	string line;
	int y = 0; int x = 0;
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
				assert(game.podWeights.count(c));
				game.pods.push_back(Pod(c, y, x));
				burrowCell.type = CellType::Room;
				burrowCell.occupied = true;
				//burrowCell.pod = &game.pods.back();
				burrowCell.podIndex = game.pods.size() - 1;
				burrowCell.endState = podSlot;
				game.podTargetColumns[podSlot] = x;
				podSlot++;
				break;
			}
			burrowRow.push_back(burrowCell);

			if (y > 0 && burrowRow[x].type == CellType::Room &&
				game.burrow[y - 1][x].type == CellType::Hall) {
				// Mark no-stopping space directly above room
				game.burrow[y - 1][x].type = CellType::Door;
			}
			x++;
		}
		game.burrow.push_back(burrowRow);
		y++;
	}
	//game.print();

	int minWeight = -1;
	GameState gameStart = game;

	/* All sequences of moves (slow)
	bool undo = false;
	while (true) {
		Move move(0, 0);
		if (undo) {
			if (game.moves.size() == 0) {
				// All moves explored
				break;
			}
			// Undo and change last move
			Move lastMove = game.popMove();
			//game.print();
			undo = false;
			move = lastMove.next();
			if (move.podIndex >= game.pods.size()) {
				// No moves possible
				undo = true;
				continue;
			}
		}
		// Find next possible move
		while (!movePossible(game, move)) {
			move = move.next();
			if (move.podIndex >= game.pods.size()) {
				// No moves possible
				undo = true;
				break;
			}
		}
		if (undo) { continue; }
		// Apply move
		game.pushMove(move);
		//game.print();
		if (game.finished()) {
			cout << "Solution found with total energy " << game.energySpent << "\n";
			if (minWeight == -1 || game.energySpent < minWeight) {
				minWeight = game.energySpent;
			}
			undo = true;
		}
	}
	*/

	//* Path search algorithm
	set<GameState> openList = { gameStart }; // Sorted by array of pod positions to avoid duplicate states
	int iters = 0;
	while (true) {
		iters++;
		// Dijkstra (slow)
		/* set<GameState>::iterator lowestEnergyPos = min_element(openList.begin(), openList.end(), compareEnergy);
		GameState lowestEnergyGame = *lowestEnergyPos;
		cout << "Lowest energy: " << lowestEnergyGame.energySpent
			<< " after " << lowestEnergyGame.moves.size() << " moves"
			<< " (queue size: " << openList.size() << ")\n";
		*/
		// A*
		set<GameState>::iterator lowestEnergyPos = min_element(openList.begin(), openList.end(), compareCost);
		GameState lowestEnergyGame = *lowestEnergyPos;
		if (iters % 100 == 0) {
			cout << "Lowest cost: " << (lowestEnergyGame.energySpent + lowestEnergyGame.heuristic)
			     << " after " << lowestEnergyGame.moves.size() << " moves"
			     << " (energy: " << lowestEnergyGame.energySpent << ", "
			     << " queue size: " << openList.size() << ")\n";
		}
		if (lowestEnergyGame.finished()) {
			minWeight = lowestEnergyGame.energySpent;
			break;
		}
		openList.erase(lowestEnergyPos);

		// Add states applying each possible move to this state
		Move move(0, 0);
		while (move.podIndex < lowestEnergyGame.pods.size()) {
			if (movePossible(lowestEnergyGame, move)) {
				GameState nextGameState = lowestEnergyGame;
				nextGameState.pushMove(move);
				nextGameState.calcHeuristic(); // for A*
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
			move = move.next();
		}
	}

	cout << "Minimum total energy: " << minWeight << "\n";
}
