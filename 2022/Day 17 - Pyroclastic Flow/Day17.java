import java.io.File;
import java.util.Arrays;
import java.util.Iterator;
import java.util.LinkedList;
import java.util.Scanner;

import java.io.FileNotFoundException;

class RockShape {
	int[] coords; // bitmap for each row from bottom to top
	int height = 0;
	int width = 0;
	public RockShape(int[] coords) {
		this.coords = coords;
		this.height = coords.length;
		// Width = highest bit position among the rows
		for (int row : coords) {
			int rw = 0;
			while (row != 0) {
				row = row >>> 1;
				rw++;
			}
			this.width = Math.max(width, rw);
		}
	}
}

class Rock {
	//RockShape shape;
	int[] coords;
	int height = 0;
	int width = 0;
	long y = 0;
	int x = 0;
	public Rock(RockShape shape) {
		//this.shape = shape;
		this.coords = shape.coords.clone();
		this.height = shape.height;
		this.width = shape.width;
	}
	void moveY(long dy) {
		this.y += dy;
	}
	void moveX(int dx, int chamberWidth) {
		if (dx > 0) {
			if (this.x + this.width >= chamberWidth) {
				// Against wall; can't shift
				return;
			}
			this.x += dx;
			for (int i = 0; i < this.height; i++) {
				this.coords[i] = this.coords[i] << dx;
			}
		} else {
			if (this.x <= 0) {
				// Against wall; can't shift
				return;
			}
			dx = Math.abs(dx);
			this.x -= dx;
			for (int i = 0; i < this.height; i++) {
				this.coords[i] = this.coords[i] >> dx;
			}
		}
	}
	String string(int chamberWidth) {
		// String representation of rock and surrounding horizontal space
		String s = "";
		for (int i = 0; i < this.height; i++) {
			if (i > 0) { s += " / "; }
			s += Chamber.lineString(this.coords[i], chamberWidth);
		}
		return s;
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
	static String lineString(int line, int width) {
		// Print a line of bits (LSB left) with the correct padding
		String s = "";
		for (int i = 0; i < width; i++) {
			s += (line & 1) == 1 ? '#' : '.';
			line = line >> 1;
		}
		return s;
	}

	LinkedList<Integer> grid = new LinkedList<Integer>();
	int width = 0;
	long gridHeight = 0;
	long stackHeight = 0;
	long numRemoved = 0;
	int FULL_ROW = 0;

	public Chamber(int width) {
		this.width = width;
		this.FULL_ROW = (1 << width) - 1;
	}
	void addRow() {
		this.grid.addLast(0);
		this.gridHeight++;
		assert this.gridHeight == (long)this.grid.size();
	}
	void truncate(int i) {
		// Remove the first i rows
		this.numRemoved += i;
		this.gridHeight -= i;
		this.grid.subList(0, i).clear();
		assert this.gridHeight == (long)this.grid.size();
	}
	Rock dropRock(LoopIterator<RockShape> shapeIt,
	              LoopIterator<Integer> jetIt) throws Exception {
		// Let a new rock appear and find its place
		Rock rock = new Rock(shapeIt.next());
		// Rocks start at x=2, 3 units above the highest rock
		rock.moveY(this.stackHeight + 3L);
		rock.moveX(2, this.width);

		// ...and alternate between moving sideways and down
		while (true) {
			int dx = jetIt.next();
			rock.moveX(dx, this.width);
			if (this.rockBlocked(rock)) {
				// Pushed into rock; undo
				rock.moveX(-dx, this.width);
			}

			rock.moveY(-1L);
			if (this.rockBlocked(rock)) {
				// Undo fall & come to rest
				rock.moveY(1L);
				break;
			}
		}
		return rock;
	}
	boolean rockBlocked(Rock rock) throws Exception {
		// True if the rock intersects existing rocks, or
		// it hits the bottom of the grid
		int i = (int)(rock.y - this.numRemoved);
		if (i < 0) {
			// Bottom of grid reached; rock hits either the
			// bottom of the chamber (good), or falls into
			// removed rows (bad)
			if (this.numRemoved > 0) {
				throw new Exception("rock reached removed row");
			}
			return true;
		}
		for (int rockRow : rock.coords) {
			if (i >= this.gridHeight) {
				// Remainder of rock is above grid bounds;
				// no more intersections possible
				return false;
			}
			if ((this.grid.get(i) & rockRow) != 0) {
				// Rock intersects existing rock
				return true;
			}
			i++;
		}
		return false;
	}
	void placeRock(Rock rock) {
		while (rock.y + rock.height >=
		       this.gridHeight + this.numRemoved) {
			this.addRow();
		}
		int i = (int)(rock.y - this.numRemoved);
		for (int rockRow : rock.coords) {
			int row = this.grid.get(i);
			row |= rockRow;
			this.grid.set(i, row);
			if (row == this.FULL_ROW) {
				// Completely filled row; rows below this can be removed
				this.truncate(i);
				i = 0;
			}
			i++;
		}
		// Update stack height
		this.stackHeight = Math.max(this.stackHeight, rock.y + rock.height);
	}
	void print() {
		Iterator<Integer> it = this.grid.descendingIterator();
		while (it.hasNext()) {
			// Print row, surrounded by walls (||)
			int line = it.next();
			String row = Chamber.lineString(line, this.width);
			System.out.println("|" + row + "|");
		}
		// Print floor (|-------|)
		System.out.print('+');
		for (int i = 0; i < this.width; i++) {
			System.out.print('-');
		}
		System.out.println('+');
	}
}

class LoopFinder {
	int runLength = 0;
	int numMissed = 0;
	boolean found = false;
	// State variables that should match
	int numConst = 0;
	int[] constVars;
	// State variables that should follow an arithmetic sequence
	int numState = 0;
	long[] stateVars; 
	long[] intervals;

	public LoopFinder(int numConst, int numState) {
		this.numConst = numConst;
		this.numState = numState;
	}
	void reset() {
		this.runLength = 0;
		this.numMissed = 0;
		this.found = false;
	}
	void loopState(long numLoops) {
		// Advance stateVars to the values after a number of loops
		for (int i = 0; i < this.numState; i++) {
			this.stateVars[i] += numLoops * this.intervals[i];
		}
	}
	void add(int[] cVars, long[] sVars) {
		// Sets this.found if a pattern of three
		// matching states in a row is found
		if (this.numMissed >= 3) {
			// Assume start state won't return;
			// reset to search for another pattern
			this.reset();
		}

		if (this.runLength == 0) {
			// Set new state
			this.constVars = cVars;
			this.stateVars = sVars;
			this.runLength++;
			return;
		}

		// Run of 1+: compare constants & calculate intervals
		if (!Arrays.equals(cVars, this.constVars)) {
			this.numMissed++;
			return;
		}
		long[] ivals = new long[this.numState];
		for (int i = 0; i < this.stateVars.length; i++) {
			ivals[i] = sVars[i] - this.stateVars[i];
		}
		if (this.runLength == 1) {
			// Set new interval
			this.stateVars = sVars;
			this.intervals = ivals;
			this.runLength++;
			return;
		}

		// Run of 2+: compare intervals
		if (!Arrays.equals(ivals, this.intervals)) {
			this.numMissed++;
			return;
		}

		// Intervals match; done
		this.stateVars = sVars;
		this.runLength++;
		this.found = true;
		return;
	}
}

public class Day17 {

	// The five rock types
	// Rows from bottom to top; bits from right to left
	static RockShape[] rockShapes = new RockShape[] {
		new RockShape(new int[] { 0b1111 }),              // -
		new RockShape(new int[] { 0b010, 0b111, 0b010 }), // +
		new RockShape(new int[] { 0b111, 0b100, 0b100 }), // J
		new RockShape(new int[] { 0b1, 0b1, 0b1, 0b1 }),  // I
		new RockShape(new int[] { 0b11, 0b11 })           // o
	};

	public static void main (String[] args)
	throws FileNotFoundException, Exception {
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
		long[] numRocks = { 2022L, 1_000_000_000_000L };
		int targetIdx = 0;
		long targetRocks = numRocks[targetIdx];

		// Keep track of the position of the first rock
		Rock rock0 = chamber.dropRock(rockIt, jetIt);
		chamber.placeRock(rock0);
		long iRock = 1;

		int lastJetI = 0;
		LoopFinder lf = new LoopFinder(3, 2);
		while (true) {
			Rock rock = chamber.dropRock(rockIt, jetIt);
			chamber.placeRock(rock);
			//System.out.println("After rock " + iRock + ":");
			//chamber.print();
			//System.out.println("Stack height: " + chamber.stackHeight);
			iRock++;

			if (!lf.found && jetIt.i < lastJetI) {
				// Check for repetition whenever jetIt loops around
				lf.add(
					new int[] { jetIt.i, rockIt.i, rock.x },
					new long[] { iRock, chamber.stackHeight }
				);
				if (lf.found) {
					System.out.println(String.format(
						"Jets loop after %d rocks", iRock
					));
				}
			}
			if (lf.found) {
				// Continue the pattern up until the
				// last wraparound before the target
				// var 0 = num rocks; var 1 = stack height
				long nextLoopRocks = lf.stateVars[0] + lf.intervals[0];
				if (nextLoopRocks < targetRocks) {
					long numLoops = (targetRocks - iRock)
					              / lf.intervals[0];
					lf.loopState(numLoops);
					iRock += numLoops * lf.intervals[0];
					chamber.stackHeight += numLoops * lf.intervals[1];
					chamber.numRemoved += numLoops * lf.intervals[1];
				}
			}

			if (iRock >= targetRocks) {
				// Print answer & continue to next part
				System.out.println(String.format(
					"Stack height after %d rocks: %d",
					iRock, chamber.stackHeight
				));
				targetIdx++;
				if (targetIdx >= numRocks.length) {
					// Done
					break;
				}
				targetRocks = numRocks[targetIdx];
			}
			lastJetI = jetIt.i;
		}
	}
}
