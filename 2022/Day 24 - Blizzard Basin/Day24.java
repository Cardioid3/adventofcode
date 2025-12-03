import java.io.File;
import java.util.ArrayList;
import java.util.Collections;
import java.util.HashMap;
import java.util.HashSet;
import java.util.regex.Pattern;
import java.util.Scanner;

import java.io.FileNotFoundException;

class BlizzardSet {
	int height = 0; int width = 0;
	// Group blizzards going in the same direction on the same line
	HashMap<Integer, HashSet<Integer>> up =
		new HashMap<Integer, HashSet<Integer>>();
	HashMap<Integer, HashSet<Integer>> down =
		new HashMap<Integer, HashSet<Integer>>();
	HashMap<Integer, HashSet<Integer>> left =
		new HashMap<Integer, HashSet<Integer>>();
	HashMap<Integer, HashSet<Integer>> right =
		new HashMap<Integer, HashSet<Integer>>();

	HashSet<Integer> getLine(HashMap<Integer, HashSet<Integer>> dir, int coord) {
		HashSet<Integer> line = dir.get(coord);
		if (line == null) {
			// Line missing; add a new one
			line = new HashSet<Integer>();
			dir.put(coord, line);
		}
		return line;
	}
	HashSet<Integer> getUpRow(int y) {
		return this.getLine(this.up, y);
	}
	HashSet<Integer> getDownRow(int y) {
		return this.getLine(this.down, y);
	}
	HashSet<Integer> getLeftCol(int x) {
		return this.getLine(this.left, x);
	}
	HashSet<Integer> getRightCol(int x) {
		return this.getLine(this.right, x);
	}
	boolean hasBlizzard(int y, int x) {
		if (this.up.containsKey(y) && this.up.get(y).contains(x)) {
			return true;
		}
		if (this.down.containsKey(y) && this.down.get(y).contains(x)) {
			return true;
		}
		if (this.left.containsKey(x) && this.left.get(x).contains(y)) {
			return true;
		}
		if (this.right.containsKey(x) && this.right.get(x).contains(y)) {
			return true;
		}
		return false;
	}
	BlizzardSet next() {
		// New set with every line of blizzards moved a step
		BlizzardSet newSet = new BlizzardSet();
		newSet.height = this.height; newSet.width = this.width;
		for (int y : this.up.keySet()) {
			int newY = Math.floorMod(y - 1, this.height);
			newSet.up.put(newY, this.up.get(y));
		}
		for (int y : this.down.keySet()) {
			int newY = Math.floorMod(y + 1, this.height);
			newSet.down.put(newY, this.down.get(y));
		}
		for (int x : this.left.keySet()) {
			int newX = Math.floorMod(x - 1, this.width);
			newSet.left.put(newX, this.left.get(x));
		}
		for (int x : this.right.keySet()) {
			int newX = Math.floorMod(x + 1, this.width);
			newSet.right.put(newX, this.right.get(x));
		}
		return newSet;
	}
}

class GameState implements Comparable<GameState> {
	int y; int x; int time;
	int heur = 0;
	BlizzardSet blizzards;

	public GameState(int y, int x, int time, BlizzardSet blizzards) {
		this.y = y; this.x = x;
		this.time = time;
		this.blizzards = blizzards;
	}
	void calcHeuristic(int endY, int endX) {
		// Manhattan distance
		this.heur = Math.abs(endY - this.y) + Math.abs(endX - this.x);
	}
	public int compareTo(GameState rhs) {
		return (this.time + this.heur) - (rhs.time + rhs.heur);
	}
}

public class Day24 {
	static int[][] moves = { // Possible moves, including standstill
		{0, 1}, {1, 0}, {0, -1}, {-1, 0}, {0, 0}
	};

	static String posKey(int y, int x, int time) {
		// String representation of the player's position and elapsed time
		return String.format("%d,%d,%d", y, x, time);
	}

	static GameState astar(GameState start, int endY, int endX) {
		start.calcHeuristic(endY, endX);
		String startKey = posKey(start.y, start.x, start.time);

		// Keep track of blizzard positions at each moment
		ArrayList<BlizzardSet> blizzardPos = new ArrayList<BlizzardSet>();
		blizzardPos.add(start.blizzards);
		int height = start.blizzards.height;
		int width = start.blizzards.width;

		HashMap<String, GameState> openSet = new HashMap<String, GameState>();
		HashSet<String> closedSet = new HashSet<String>();
		openSet.put(startKey, start);
		int numIters = 0;
		while (true) {
			GameState minState = Collections.min(openSet.values());
			String minPosKey = posKey(minState.y, minState.x, minState.time);
			if (numIters % 100 == 0) {
				System.out.println(String.format(
					"Current best path cost: %d after %d minutes remaining (position %d,%d)",
					minState.time + minState.heur, minState.time,
					minState.y, minState.x
				));
			}

			if (minState.y == endY && minState.x == endX) {
				// Done
				return minState;
			}

			// Get the next blizzard positions
			int nextTime = minState.time + 1;
			int nextTimeOffset = nextTime - start.time;
			BlizzardSet nextBlizzards;
			if (nextTimeOffset < blizzardPos.size()) {
				nextBlizzards = blizzardPos.get(nextTimeOffset);
			} else {
				nextBlizzards = minState.blizzards.next();
				blizzardPos.add(nextBlizzards);
				assert nextTimeOffset == blizzardPos.size() - 1;
			}

			// Next possible steps
			for (int[] move : moves) {
				int y = minState.y + move[0];
				int x = minState.x + move[1];
				// Check if new spot is in bounds and blizzard-free
				// (note that start/end are "out of bounds" of the grid)
				if (!(y >= 0 && y < height && x >= 0 && x < width ||
				      y == start.y && x == start.x ||
				      y == endY && x == endX)) {
					continue;
				}
				if (nextBlizzards.hasBlizzard(y, x)) {
					continue;
				}

				String nextPosKey = posKey(y, x, nextTime);
				// Move here, if there has not already been
				// a state visiting this spot at this time
				if (openSet.containsKey(nextPosKey) ||
					closedSet.contains(nextPosKey)) {
					continue;
				}

				GameState next = new GameState(y, x, nextTime, nextBlizzards);
				next.calcHeuristic(endY, endX);
				openSet.put(nextPosKey, next);
			}

			closedSet.add(minPosKey);
			openSet.remove(minPosKey);
			if (openSet.size() == 0) {
				System.out.println("No solution found");
				return null;
			}
			numIters++;
		}
	}

	public static void main (String[] args)
	throws FileNotFoundException {
		// Open file
		File inputFile = new File("input.txt");
		Scanner fileReader = new Scanner(inputFile);

		// Exclude the walls in room bounds, so top/left walls are at -1
		Pattern startOrEndLine = Pattern.compile("#+\\.#+");
		BlizzardSet blizzards = new BlizzardSet();
		int endY = 0; int endX = 0;

		// First row: starting position
		String line = fileReader.nextLine();
		assert startOrEndLine.matcher(line).matches();
		int startY = -1; int startX = line.indexOf('.') - 1;

		int width = 0;
		int y = 0;
		while (fileReader.hasNextLine()) {
			line = fileReader.nextLine();
			if (startOrEndLine.matcher(line).matches()) {
				// Last row: end position
				endY = y; endX = line.indexOf('.') - 1;
				break;
			}

			// Intermediate row
			assert line.charAt(0) == '#' &&
			       line.charAt(line.length() - 1) == '#';
			width = Math.max(width, line.length() - 2);
			//HashMap<Integer, HashSet<Blizzard>> blizRow = blizzards.getRow(y);
			for (int x = 0; x < width; x++) {
				char c = line.charAt(x + 1);
				if (c == '.') {
					continue;
				}
				// Arrow char: add blizzard
				switch (c) {
					case '^': blizzards.getUpRow   (y).add(x); break;
					case 'v': blizzards.getDownRow (y).add(x); break;
					case '<': blizzards.getLeftCol (x).add(y); break;
					case '>': blizzards.getRightCol(x).add(y); break;
					default:
						System.out.println("Unknown character in room: " + c);
						break;
				}
			}
			y++;
		}
		blizzards.height = y;
		blizzards.width = width;
		System.out.println(String.format(
			"Room size: %d x %d, start: (%d,%d), end: (%d,%d)",
			blizzards.height, blizzards.width, startY, startX, endY, endX
		));

		// Part 1: minimum time to reach end while dodging blizzards
		GameState start = new GameState(startY, startX, 0, blizzards);
		GameState end = astar(start, endY, endX);
		if (end == null) {return;}
		System.out.println("Minimum time to reach end: " + end.time);

		// Part 2: move back to the start and to the end again
		// We can continue from the previous shortest path, since a
		// longer path that results in a shorter overall path would be
		// equivalent to waiting at an endpoint for a few minutes.
		start = astar(end, startY, startX);
		if (start == null) {return;}
		end = astar(start, endY, endX);
		if (end == null) {return;}
		System.out.println("Minimum time to reach end twice: " + end.time);
	}
}

