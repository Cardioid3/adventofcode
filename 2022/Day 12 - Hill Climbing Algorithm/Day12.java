import java.io.File;
import java.util.ArrayList;
import java.util.Arrays;
import java.util.Collections;
import java.util.HashMap;
import java.util.HashSet;
import java.util.Scanner;

import java.io.FileNotFoundException;

class Climber implements Comparable<Climber> {
	int[] pos = { 0, 0 };
	int elevation = 0;
	int steps = 0;
	int heuristic = 0;
	public Climber(int[] pos, int elevation, int steps) {
		this.pos = pos;
		this.elevation = elevation;
		this.steps = steps;
	}
	public int compareTo(Climber rhs) {
		return (this.steps + this.heuristic) - (rhs.steps + rhs.heuristic);
	}
}

public class Day12 {
	static int[][] conn4 = { {0, 1}, {1, 0}, {0, -1}, {-1, 0} };

	static String posKey(int[] pos) {
		return String.format("%d,%d", pos[0], pos[1]);
	}

	static int heuristic(int[] pos, int elev, int[] end, int endElev) {
		// Climber must move at least the Manhattan distance, but
		// must also pass through every intermediate elevation level
		int manh = Math.abs(end[0] - pos[0]) + Math.abs(end[1] - pos[1]);
		return Math.max(manh, endElev - elev);
	}

	interface WinCondition {
		boolean eval(Climber climber);
	}
	interface Heuristic {
		int eval(Climber climber);
	}
	interface ElevationCondition {
		boolean eval(int fromElev, int toElev);
	}

	static int pathFind(ArrayList<ArrayList<Integer>> grid, int[] start,
	                    WinCondition winCond, Heuristic heur,
	                    ElevationCondition elevCond) {
		// Find best solution using A* or Dijkstra; return number of steps
		int height = grid.size();
		int width = grid.get(0).size();
		int startElev = grid.get(start[0]).get(start[1]);

		Climber climber = new Climber(start, startElev, 0);
		climber.heuristic = heur.eval(climber);

		HashMap<String, Climber> openSet = new HashMap<String, Climber>();
		HashSet<String> closedSet = new HashSet<String>();
		openSet.put(posKey(climber.pos), climber);
		int numIters = 0;
		while (true) {
			Climber minClimber = Collections.min(openSet.values());
			String minPosKey = posKey(minClimber.pos);
			/*if (numIters % 10 == 0) {
				System.out.println(String.format(
					"Current best: (%s) [%s] with %d steps (est. cost: %d)",
					minPosKey, (char)('a' + minClimber.elevation),
					minClimber.steps, minClimber.steps + minClimber.heuristic
				));
			}*/
			if (winCond.eval(minClimber)) {
				// Done
				return minClimber.steps;
			}

			// Next possible steps
			for (int[] move : conn4) {
				int y = minClimber.pos[0] + move[0];
				int x = minClimber.pos[1] + move[1];
				if (y >= 0 && y < height && x >= 0 && x < width) {
					int nextElev = grid.get(y).get(x);
					if (elevCond.eval(minClimber.elevation, nextElev)) {
						int[] nextPos = { y, x };
						String nextPosKey = posKey(nextPos);
						int steps = minClimber.steps + 1;
						if (closedSet.contains(nextPosKey) ||
						    openSet.containsKey(nextPosKey) &&
						    openSet.get(nextPosKey).steps <= steps) {
							// If position is in open set, overwrite
							// it unless the cost is higher than before;
							// if it's in closed set, always skip
							continue;
						}
						// Add to open set
						Climber next = new Climber(nextPos, nextElev, steps);
						next.heuristic = heur.eval(next);
						openSet.put(nextPosKey, next);
					}
				}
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

		// Parse elevation grid
		ArrayList<ArrayList<Integer>> grid = new ArrayList<ArrayList<Integer>>();
		int[] start = {0, 0}; int[] end = {0, 0};
		int startElev = 0; int endElev = 25; // start is a, end is z
		int width = 0; int i = 0;
		while (fileReader.hasNextLine()) {
			String line = fileReader.nextLine();
			assert(width == 0 || width == line.length()); // Constant row width
			width = Math.max(width, line.length());

			ArrayList<Integer> row = new ArrayList<Integer>();
			for (int j = 0; j < line.length(); j++) {
				char c = line.charAt(j);
				if (Character.isLowerCase(c)) {
					// Elevation (a=0, z=25)
					int elev = (int)(c - 'a');
					row.add(elev);
				} else {
					// Special character (S or E)
					switch (c) {
					case 'S':
						// Start position
						row.add(startElev);
						start[0] = i; start[1] = j;
						break;
					case 'E':
						// End position
						row.add(endElev);
						end[0] = i; end[1] = j;
						break;
					default:
						System.out.println(String.format("Unknown character: %s", c));
						break;
					}
				}
			}
			grid.add(row);
			i++;
		}
		System.out.println(String.format(
			"Start point: (%d,%d) [%s], end point: (%d,%d) [%s]",
			start[0], start[1], (char)('a' + startElev),
			end[0], end[1], (char)('a' + endElev)
		));

		// Part 1: fewest steps to climb from start to end
		// Use A*
		int numSteps = pathFind(grid, start,
			// Win when reaching end position
			(Climber cl) -> Arrays.equals(cl.pos, end),
			// Heuristic function based on distance and elevation diff
			(Climber cl) -> heuristic(cl.pos, cl.elevation, end, endElev),
			// Cannot increase elevation by more than one at a time
			(int fromElev, int toElev) -> toElev <= fromElev + 1
		);
		System.out.println(String.format(
			"Number of steps from start to end: %s", numSteps
		));

		// Part 1: fewest steps from any 'a' point to end
		// Start at the end and run Dijkstra until an 'a' is found
		numSteps = pathFind(grid, end,
			// Win when reaching starting elevation
			(Climber cl) -> cl.elevation == startElev,
			// No heuristic
			(Climber cl) -> 0,
			// Invert elevation condition (no going down more than 1)
			(int fromElev, int toElev) -> toElev >= fromElev - 1
		);
		System.out.println(String.format(
			"Number of steps from any point at level A to end: %s", numSteps
		));
	}
}
