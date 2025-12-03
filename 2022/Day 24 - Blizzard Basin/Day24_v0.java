import java.io.File;
import java.util.ArrayList;
import java.util.Collections;
import java.util.HashMap;
import java.util.HashSet;
import java.util.regex.Pattern;
import java.util.Scanner;

import java.io.FileNotFoundException;

class Blizzard {
	int dy; int dx;
	public Blizzard(int dy, int dx) {
		this.dy = dy; this.dx = dx;
	}
}

class BlizzardSet {
	HashMap<Integer, HashMap<Integer, HashSet<Blizzard>>> grid =
		new HashMap<Integer, HashMap<Integer, HashSet<Blizzard>>>();

	HashMap<Integer, HashSet<Blizzard>> getRow(int y) {
		HashMap<Integer, HashSet<Blizzard>> row = this.grid.get(y);
		if (row == null) {
			// Row missing; add a new one
			row = new HashMap<Integer, HashSet<Blizzard>>();
			this.grid.put(y, row);
		}
		return row;
	}
	HashSet<Blizzard> getCell(HashMap<Integer, HashSet<Blizzard>> row, int x) {
		HashSet<Blizzard> cell = row.get(x);
		if (cell == null) {
			// Cell missing; add a new one
			cell = new HashSet<Blizzard>();
			row.put(x, cell);
		}
		return cell;
	}
	HashSet<Blizzard> getCell(int y, int x) {
		return this.getCell(this.getRow(y),x );
	}
	boolean hasBlizzard(int y, int x) {
		return this.getCell(y, x).size() > 0;
	}
	BlizzardSet next(int height, int width) {
		// New set with every blizzard moved a step
		BlizzardSet newSet = new BlizzardSet();
		for (int y : this.grid.keySet()) {
			HashMap<Integer, HashSet<Blizzard>> row = this.getRow(y);
			HashMap<Integer, HashSet<Blizzard>> newRow = newSet.getRow(y);
			// Neighbouring rows in new grid (with vertical wrap)
			HashMap<Integer, HashSet<Blizzard>> newPrevRow =
				newSet.getRow(Math.floorMod(y - 1, height));
			HashMap<Integer, HashSet<Blizzard>> newNextRow =
				newSet.getRow(Math.floorMod(y + 1, height));
			for (int x : row.keySet()) {
				for (Blizzard blizzard : this.getCell(row, x)) {
					// Add to new position in new grid
					int newX = Math.floorMod(x + blizzard.dx, width);
					switch (blizzard.dy) {
					case -1:
						this.getCell(newPrevRow, newX).add(blizzard); break;
					case 0:
						this.getCell(newRow,     newX).add(blizzard); break;
					case 1:
						this.getCell(newNextRow, newX).add(blizzard); break;
					default:
						System.out.println("Unknown dy: " + blizzard.dy); break;
					}
				}
			}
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

	static int astar(BlizzardSet startBlizzards, int startY, int startX,
	                 int endY, int endX, int height, int width) {
		// Keep track of blizzard position at each moment
		ArrayList<BlizzardSet> blizzardPos = new ArrayList<BlizzardSet>();
		blizzardPos.add(startBlizzards);

		GameState start = new GameState(startY, startX, 0, startBlizzards);
		start.calcHeuristic(endY, endX);
		String startKey = posKey(startY, startX, 0);

		HashMap<String, GameState> openSet = new HashMap<String, GameState>();
		HashSet<String> closedSet = new HashSet<String>();
		openSet.put(startKey, start);
		int numIters = 0;
		while (true) {
			GameState minState = Collections.min(openSet.values());
			String minPosKey = posKey(minState.y, minState.x, minState.time);
			if (numIters % 10 == 0) {
				System.out.println(String.format(
					"Current best path cost: %d after %d minutes remaining (position %d,%d)",
					minState.time + minState.heur, minState.time,
					minState.y, minState.x
				));
			}

			if (minState.y == endY && minState.x == endX) {
				// Done
				return minState.time;
			}

			// Get the next blizzard positions
			int nextTime = minState.time + 1;
			BlizzardSet nextBlizzards;
			if (nextTime < blizzardPos.size()) {
				nextBlizzards = blizzardPos.get(nextTime);
			} else {
				nextBlizzards = minState.blizzards.next(height, width);
				blizzardPos.add(nextBlizzards);
				assert nextTime == blizzardPos.size() - 1;
			}

			// Next possible steps
			for (int[] move : moves) {
				int y = minState.y + move[0];
				int x = minState.x + move[1];
				// Check if new spot is in bounds and blizzard-free
				// (note that start/end are "out of bounds" of the grid)
				if (!(y >= 0 && y < height && x >= 0 && x < width ||
				      y == startY && x == startX ||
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
				return 0;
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
		int height = 0; int width = 0;
		int endY = 0; int endX = 0;

		// First row: starting position
		String line = fileReader.nextLine();
		assert startOrEndLine.matcher(line).matches();
		int startY = -1; int startX = line.indexOf('.') - 1;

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
			HashMap<Integer, HashSet<Blizzard>> blizRow = blizzards.getRow(y);
			for (int x = 0; x < width; x++) {
				char c = line.charAt(x + 1);
				if (c == '.') {
					continue;
				}
				// Arrow char: add blizzard
				HashSet<Blizzard> blizCell = blizzards.getCell(blizRow, x);
				switch (c) {
					case '^': blizCell.add(new Blizzard(-1,  0)); break;
					case 'v': blizCell.add(new Blizzard( 1,  0)); break;
					case '<': blizCell.add(new Blizzard( 0, -1)); break;
					case '>': blizCell.add(new Blizzard( 0,  1)); break;
					default:
						System.out.println("Unknown character in room: " + c);
						break;
				}
			}
			y++;
		}
		height = y;
		System.out.println(String.format(
			"Room size: %d x %d, start: (%d,%d), end: (%d,%d)",
			height, width, startY, startX, endY, endX
		));

		// Part 1: minimum time to reach end while dodging blizzards
		int minTime = astar(blizzards, startY, startX, endY, endX, height, width);
		System.out.println("Minimum time to reach end: " + minTime);
	}
}

