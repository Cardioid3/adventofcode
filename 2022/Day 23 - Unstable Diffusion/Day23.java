import java.io.File;
import java.util.TreeMap;
import java.util.LinkedList;
import java.util.Scanner;

import java.io.FileNotFoundException;

class Elf {
	int y; int x;
	int newY; int newX;
	boolean moves = false;
	boolean moveUndone = false;

	public Elf(int y, int x) {
		this.y = y; this.x = x;
	}
	void proposeMove(int nb, LinkedList<Move> movePrio) {
		this.newY = this.y; this.newX = this.x;
		this.moves = false;
		if (nb == 0) {
			// No neighbours; don't move
			return;
		}
		for (Move move : movePrio) {
			if ((nb & move.nb) == 0) {
				// No neighbours in the three cells in this direction
				this.newY += move.dy; this.newX += move.dx;
				this.moves = true;
				return;
			}
		}
		// No valid direction
		return;
	}
}

class Move {
	int nb; int dy; int dx;
	public Move(int nb, int dy, int dx) {
		this.nb = nb; this.dy = dy; this.dx = dx;
	}
}

class SparseGrid {
	TreeMap<Integer, TreeMap<Integer, Elf>> rows =
		new TreeMap<Integer, TreeMap<Integer, Elf>>();

	TreeMap<Integer, Elf> getRow(int y) {
		TreeMap<Integer, Elf> row = this.rows.get(y);
		if (row == null) {
			// Row missing; add a new one
			row = new TreeMap<Integer, Elf>();
			this.rows.put(y, row);
		}
		return row;
	}
	void add(int y, int x, Elf elf) {
		this.getRow(y).put(x, elf);
	}
	Elf remove(int y, int x) {
		return this.getRow(y).remove(x);
	}
	int[] getBounds() {
		// Find the minimum bounding rectangle
		int minY = Integer.MAX_VALUE; int maxY = Integer.MIN_VALUE;
		int minX = Integer.MAX_VALUE; int maxX = Integer.MIN_VALUE;
		for (int y : this.rows.keySet()) {
			TreeMap<Integer, Elf> row = this.getRow(y);
			for (int x : row.keySet()) {
				minY = Math.min(minY, y); maxY = Math.max(maxY, y);
				minX = Math.min(minX, x); maxX = Math.max(maxX, x);
			}
		}
		return new int[] { minY, minX, maxY, maxX };
	}
	SparseGrid copy() {
		// New TreeMap instances, same Elf instances
		SparseGrid newGrid = new SparseGrid();
		for (int y : this.rows.keySet()) {
			newGrid.rows.put(y, (TreeMap)this.getRow(y).clone());
		}
		return newGrid;
	}
	void print() {
		int[] bounds = this.getBounds();
		int minY = bounds[0]; int minX = bounds[1];
		int maxY = bounds[2]; int maxX = bounds[2];
		//**/System.out.println(String.format("Grid bounds: %d,%d,%d,%d", minY, minX, maxY, maxX));
		int y = minY;
		for (int rowY : this.rows.keySet()) {
			TreeMap<Integer, Elf> row = this.getRow(rowY);
			// Empty rows
			while (y < rowY) {
				for (int x = minX; x <= maxX; x++) {
					System.out.print('.');
				}
				System.out.println(); y++;
			}
			// Filled row
			int x = minX;
			for (int colX : row.keySet()) {
				// Empty spots before next elf
				while (x < colX) { System.out.print('.'); x++; }
				// Elf
				System.out.print('#'); x++;
			}
			// Empty spots after last elf
			while (x <= maxX) { System.out.print('.'); x++; }
			System.out.println(); y++;
		}
	}
}

class GameState {
	int numElves = 0;
	SparseGrid grid = new SparseGrid();
	LinkedList<Move> movePrio = new LinkedList<Move>();

	void getMoves() {
		// Order of directions considered by elves
		this.movePrio.clear();
		this.movePrio.addLast(new Move(0b11100000, -1,  0)); // north
		this.movePrio.addLast(new Move(0b00001110,  1,  0)); // south
		this.movePrio.addLast(new Move(0b10000011,  0, -1)); // west
		this.movePrio.addLast(new Move(0b00111000,  0,  1)); // east
	}
	void shiftMove() {
		// Move the first direction to the end
		this.movePrio.addLast(this.movePrio.removeFirst());
	}
	int doRound() {
		// Return number of moved elves
		SparseGrid newGrid = this.grid.copy();
		int numMoved = 0;
		for (int y : this.grid.rows.keySet()) {
			TreeMap<Integer, Elf> row = this.grid.rows.get(y);
			TreeMap<Integer, Elf> prevRow = this.grid.rows.get(y - 1);
			TreeMap<Integer, Elf> nextRow = this.grid.rows.get(y + 1);
			for (Elf elf : row.values()) {
				// Get bitmap of neighbours starting top left
				int nb = 0;
				if (prevRow != null) {
					if (prevRow.containsKey(elf.x - 1)) { nb |= 128; }
					if (prevRow.containsKey(elf.x    )) { nb |=  64; }
					if (prevRow.containsKey(elf.x + 1)) { nb |=  32; }
				}
				if (row.containsKey(elf.x + 1)) { nb |= 16; }
				if (nextRow != null) {
					if (nextRow.containsKey(elf.x + 1)) { nb |=   8; }
					if (nextRow.containsKey(elf.x    )) { nb |=   4; }
					if (nextRow.containsKey(elf.x - 1)) { nb |=   2; }
				}
				if (row.containsKey(elf.x - 1)) { nb |= 1; }
				//**/System.out.println(String.format("Elf (%d,%d) has neighbours: %s", elf.y, elf.x, Integer.toBinaryString(nb)));
				// Move elf
				elf.proposeMove(nb, this.movePrio);
				if (elf.moves) {
					//**/System.out.println(String.format("Elf (%d,%d) wants to move to (%d,%d)", elf.y, elf.x, elf.newY, elf.newX));
					// Undo move if another elf
					// wants to move to the same spot
					TreeMap<Integer, Elf> newRow = newGrid.getRow(elf.newY);
					if (newRow.containsKey(elf.newX)) {
						elf.moves = false;
						Elf otherElf = newRow.get(elf.newX);
						//**/System.out.println(String.format("Conflict found with elf (%d,%d)", otherElf.y, otherElf.x));
						assert otherElf != elf;
						// Undo the other elf's move, but keep it
						// in the new spot in newGrid for now
						// in case a third elf wants to go here
						otherElf.moves = false;
						otherElf.moveUndone = true;;
					} else {
						// No conflict (yet); move the elf here
						newGrid.getRow(elf.y).remove(elf.x);
						newRow.put(elf.newX, elf);
					}
				}//**/ else {System.out.println(String.format("Elf (%d,%d) does not move", elf.y, elf.x));}
			}
		}
		// Revisit all elves to undo cancelled moves in the newGrid,
		// and to update the elves' coordinates and reset flags.
		// Elves may be visited twice if they move down within the loop,
		// but nothing will happen since the flags will already be reset.
		for (int y : newGrid.rows.keySet()) {
			TreeMap<Integer, Elf> row = newGrid.getRow(y);
			// Copy keys into array to avoid concurrent modification
			// (not necessary for rows since no rows can be added/removed here)
			Integer[] colKeys = row.keySet().toArray(new Integer[row.size()]);
			for (int x : colKeys) {
				Elf elf = row.get(x);
				if (elf.moveUndone) {
					row.remove(x);
					newGrid.getRow(elf.y).put(elf.x, elf);
					elf.moveUndone = false;
				}
				if (elf.moves) {
					elf.y = elf.newY; elf.x = elf.newX;
					elf.moves = false;
					numMoved++;
					assert y == elf.y && x == elf.x;
				}
			}
		}
		// Shift the first considered direction to the end &
		// save the new grid
		this.shiftMove();
		this.grid = newGrid;
		return numMoved;
	}
	long countEmptyTiles() {
		// Get the area of the bounding rectangle
		// and subtract filled spots
		int[] bounds = this.grid.getBounds();
		int height = bounds[2] - bounds[0] + 1;
		int width  = bounds[3] - bounds[1] + 1;
		return (long)height * (long)width - (long)this.numElves;
	}
}

public class Day23 {

	public static void main (String[] args)
	throws FileNotFoundException {
		// Open file
		File inputFile = new File("input.txt");
		Scanner fileReader = new Scanner(inputFile);

		// Parse grid of elves
		GameState grove = new GameState();
		int y = 0;
		while (fileReader.hasNextLine()) {
			String line = fileReader.nextLine();
			TreeMap<Integer, Elf> row = grove.grid.getRow(y);
			for (int x = 0; x < line.length(); x++) {
				if (line.charAt(x) == '#') {
					Elf elf = new Elf(y, x);
					row.put(x, elf);
					grove.numElves++;
				}
			}
			y++;
		}
		//grove.grid.print();

		// Part 1: number of empty spots after 10 rounds
		// Part 2: number of rounds until no moves
		grove.getMoves();
		int numMoved = 0;
		int round = 0;
		do {
			round++;
			numMoved = grove.doRound();
			if (round % 50 == 0) {
				// Print progress
				System.out.println(String.format(
					"Round %d: %d moved", round, numMoved
				));
			}
			if (round == 10) {
				// Answer of Part 1
				long empty = grove.countEmptyTiles();
				System.out.println(String.format(
					"Empty tiles after 10 rounds: %d", empty
				));
			}
		} while (numMoved > 0);
		// Answer of Part 2 (with bonus empty tile count)
		long empty = grove.countEmptyTiles();
		System.out.println(String.format(
			"First round with no moves: %d (%d empty tiles)", round, empty
		));
	}
}

