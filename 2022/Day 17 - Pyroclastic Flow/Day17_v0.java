import java.io.File;
import java.util.ArrayList;
import java.util.Collections;
import java.util.Scanner;

import java.io.FileNotFoundException;

class RockShape {
	int[][] coords; // (y,x), (y,x), ...
	int height = 0;
	int width = 0;
	public RockShape(int[][] coords) {
		this.coords = coords;
		// height/width = offset to highest coordinates
		for (int[] point : coords) {
			this.height = Math.max(this.height, point[0]);
			this.width = Math.max(this.width, point[1]);
		}
	}
}

class Rock {
	RockShape shape;
	int y = 0;
	int x = 0;
	public Rock(RockShape shape) {
		this.shape = shape;
	}
}

class LoopIterator<T> {
	T[] items;
	int length;
	int i = 0;
	public LoopIterator(T[] items) {
		this.items = items;
		this.length = items.length;
	}
	T next() {
		T item = this.items[this.i];
		this.i = (this.i + 1) % this.length;
		return item;
	}
}

class Chamber {
	ArrayList<ArrayList<Boolean>> grid = new ArrayList<ArrayList<Boolean>>();
	int width = 0;
	int height = 0;
	int stackHeight = 0;

	public Chamber(int width) {
		this.width = width;
	}
	void addRow() {
		ArrayList<Boolean> row = new ArrayList<Boolean>(this.width);
		for (int i = 0; i < this.width; i++) {
			row.add(false);
		}
		this.grid.add(row);
		this.height++;
		assert this.height == this.grid.size();
	}
	Rock dropRock(LoopIterator<RockShape> shapeIt,
	              LoopIterator<Integer> jetIt) {
		// Let a new rock appear and find its place
		Rock rock = new Rock(shapeIt.next());
		// Rocks start at x=2, 3 units above the highest rock
		rock.y = this.stackHeight + 3;
		rock.x = 2;

		// ...and alternate between moving sideways and down
		while (true) {
			int dx = jetIt.next();
			rock.x += dx;
			if (this.rockBlocked(rock)) {
				// Wall hit; undo move
				rock.x -= dx;
			}

			rock.y -= 1;
			if ((this.rockBlocked(rock))) {
				// Come to rest
				rock.y += 1;
				break;
			}
		}
		return rock;
	}
	void placeRock(Rock rock) {
		while (this.height <= rock.y + rock.shape.height) {
			this.addRow();
		}
		for (int[] point : rock.shape.coords) {
			int py = rock.y + point[0]; int px = rock.x + point[1];
			assert py >= 0 && py < this.height && px >= 0 &&
			       px < this.width && !this.grid.get(py).get(px);
			this.grid.get(py).set(px, true);
			// Stack height = index of highest filled row + 1
			this.stackHeight = Math.max(this.stackHeight, py + 1);
		}
	}
	boolean rockBlocked(Rock rock) {
		for (int[] point : rock.shape.coords) {
			int py = rock.y + point[0]; int px = rock.x + point[1];
			// Row py may not exist in the grid yet
			if (py < 0 || px < 0 || px >= this.width ||
			    (py < this.height && this.grid.get(py).get(px))) {
				// Rock can't be in this spot
				return true;
			}
		}
		return false;
	}
	void print() {
		for (int i = this.height - 1; i >= 0; i--) {
			ArrayList<Boolean> row = this.grid.get(i);
			System.out.print('|');
			for (Boolean cell : row) {
				System.out.print(cell ? '#' : '.');
			}
			System.out.print('|');
			System.out.println();
		}
		System.out.print('+');
		for (int i = 0; i < this.width; i++) {
			System.out.print('-');
		}
		System.out.println('+');
	}
}

public class Day17 {

	// The five rock types (positive Y = up; coords
	// relative to the bottom left of the bounding box)
	static RockShape[] rockShapes = new RockShape[] {
		new RockShape(new int[][] { {0,0}, {0,1}, {0,2}, {0,3} }),        // -
		new RockShape(new int[][] { {0,1}, {1,0}, {1,1}, {1,2}, {2,1} }), // +
		new RockShape(new int[][] { {0,0}, {0,1}, {0,2}, {1,2}, {2,2} }), // J
		new RockShape(new int[][] { {0,0}, {1,0}, {2,0}, {3,0} }),        // I
		new RockShape(new int[][] { {0,0}, {0,1}, {1,1}, {1,0} })         // o
	};

	public static void main (String[] args)
	throws FileNotFoundException {
		// Open file
		File inputFile = new File("input.txt");
		Scanner fileReader = new Scanner(inputFile);

		// File is a single line of jet directions
		assert fileReader.hasNextLine();
		String line = fileReader.nextLine();
		Integer[] jets = new Integer[line.length()];
		for (int i = 0; i < line.length(); i++) {
			char c = line.charAt(i);
			switch (c) {
				case '<': jets[i] = -1; break;
				case '>': jets[i] =  1; break;
				default: assert false; break;
			}
		}
		System.out.println("Number of jets: " + jets.length);
		LoopIterator<Integer> jetIt = new LoopIterator<Integer>(jets);
		LoopIterator<RockShape> rockIt = new LoopIterator<RockShape>(rockShapes);

		int chamberWidth = 7;
		Chamber chamber = new Chamber(chamberWidth);

		// Part 1: height of stack after 2022 rocks
		// Part 2: height of stack after 1e12 rocks
		long numRocks1 = 2022;
		long numRocks2 = 1_000_000_000_000L;

		// Keep track of the position of the first rock
		Rock rock0 = chamber.dropRock(rockIt, jetIt);
		chamber.placeRock(rock0);
		long iRock = 1;

		while (iRock < numRocks2) {
			Rock rock = chamber.dropRock(rockIt, jetIt);
			chamber.placeRock(rock);
			//System.out.println("After rock " + iRock + ":");
			//chamber.print();
			iRock++;

			if (rockIt.i == 0 && jetIt.i == 0) {
				System.out.println(String.format(
					"Rocks and jets line up after %d rocks", iRock
				));
				return;
			}

			if (iRock == numRocks1) {
				System.out.println(String.format(
					"Stack height after %d rocks: %d",
					numRocks1, chamber.stackHeight
				));
			}
		}
		System.out.println(String.format(
			"Stack height after %d rocks: %d",
			numRocks2, chamber.stackHeight
		));
	}
}
