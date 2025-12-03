import java.io.File;
import java.util.ArrayList;
import java.util.Arrays;
import java.util.regex.Matcher;
import java.util.regex.Pattern;
import java.util.Scanner;

import java.io.FileNotFoundException;

enum Cell { Air, Rock, Sand; }

class Sandfall {
	Cell[][] grid;
	int height; int width;
	int refY; int refX;
	public Sandfall(int height, int width, int refY, int refX) {
		this.height = height; this.width = width;
		this.refY = refY; this.refX = refX;
		this.grid = new Cell[height][width];
		for (Cell[] row : this.grid) {
			Arrays.fill(row, Cell.Air);
		}
	}
	void drawLine(int[] from, int[] to) {
		// Set a line in the grid to rock
		int y0 = from[0] - this.refY; int y1 = to[0] - this.refY;
		int x0 = from[1] - this.refX; int x1 = to[1] - this.refX;
		// Find line direction (horizontal or vertical only)
		int dy = Integer.signum(y1 - y0);
		int dx = Integer.signum(x1 - x0);
		assert dy == 0 || dx == 0;
		// Change cells on the line (incl. both endpoints)
		int y = y0; int x = x0;
		while (y != y1 || x != x1) {
			this.grid[y][x] = Cell.Rock;
			y += dy;
			x += dx;
		}
		this.grid[y1][x1] = Cell.Rock;
	}
	boolean inBounds(int y, int x) {
		return y >= 0 && y < this.height &&
		       x >= 0 && x < this.width;
	}
	boolean drop(int y, int x, boolean addFloor) {
		// Drop some sand & return whether it lands
		y -= this.refY; x -= this.refX;
		if (this.grid[y][x] != Cell.Air) {
			// Source blocked
			return false;
		}
		while (this.inBounds(y, x)) {
			if (!addFloor || y < this.height - 1) {
				// Try moving down, down-left and down-right in that order
				if (!this.inBounds(y + 1, x) ||
					this.grid[y + 1][x] == Cell.Air) {
					y += 1;
					continue;
				}
				if (!this.inBounds(y + 1, x - 1) ||
					this.grid[y + 1][x - 1] == Cell.Air) {
					y += 1; x -= 1;
					continue;
				}
				if (!this.inBounds(y + 1, x + 1) ||
					this.grid[y + 1][x + 1] == Cell.Air) {
					y += 1; x += 1;
					continue;
				}
			}
			// No moves possible (or floor reached); sand rests
			this.grid[y][x] = Cell.Sand;
			return true;
		}
		// Sand left the grid
		return false;
	}
	void print() {
		for (Cell[] row : this.grid) {
			for (Cell cell : row) {
				char c = cell == Cell.Air  ? '.'
				       : cell == Cell.Rock ? '#'
				       : cell == Cell.Sand ? 'o' : '?';
				System.out.print(c);
			}
			System.out.println();
		}
	}
}

public class Day14 {

	public static void main (String[] args)
	throws FileNotFoundException {
		// Open file
		File inputFile = new File("input.txt");
		Scanner fileReader = new Scanner(inputFile);

		// First do a pass of the input data to get the range of coordinates
		// Start at the sand source (0, 500)
		int sandY = 0; int sandX = 500;
		int minY = sandY; int minX = sandX;
		int maxY = sandY; int maxX = sandX;
		fileReader.useDelimiter(" \\-> |[\\r\\n]+");
		Pattern pointPtn = Pattern.compile("(\\-?\\d+),(\\-?\\d+)");
		while (fileReader.hasNext()) {
			String point = fileReader.next();
			Matcher m = pointPtn.matcher(point);
			if (m.matches()) {
				int x = Integer.parseInt(m.group(1));
				int y = Integer.parseInt(m.group(2));
				minY = Math.min(minY, y); minX = Math.min(minX, x);
				maxY = Math.max(maxY, y); maxX = Math.max(maxX, x);
			} else {
				System.out.println("Point match failed: " + point);
			}
		}
		System.out.println(String.format(
			"Rock bounds: (%d,%d,%d,%d);",
			minY, minX, maxY, maxX
		));

		// For part 2, expand the grid to fit a right triangle with its apex
		// at the sand source and its base one unit below the lowest rock
		maxY += 1;
		int triangleHeight = maxY - sandY;
		minX = Math.min(minX, sandX - triangleHeight);
		maxX = Math.max(maxX, sandX + triangleHeight);
		int height = maxY - minY + 1;
		int width = maxX - minX + 1;
		System.out.println(String.format(
			"Grid bounds: (%d,%d,%d,%d); size: %d x %d",
			minY, minX, maxY, maxX, height, width
		));

		Sandfall sandfall = new Sandfall(height, width, minY, minX);

		// Reset input stream to parse rock paths and fill grid
		fileReader = new Scanner(inputFile);
		while (fileReader.hasNextLine()) {
			String line = fileReader.nextLine();

			Scanner pathScan = new Scanner(line);
			pathScan.useDelimiter(" \\-> ");
			int[] lastCoords = null;
			while (pathScan.hasNext()) {
				String point = pathScan.next();
				Matcher m = pointPtn.matcher(point);
				if (m.matches()) {
					int[] coords = { // y, x
						Integer.parseInt(m.group(2)),
						Integer.parseInt(m.group(1))
					};
					if (lastCoords != null) {
						sandfall.drawLine(lastCoords, coords);
					}
					lastCoords = coords;

				} else {
					System.out.println("Point match failed: " + point);
				}
			}
		}

		// Part 1: amount of sand that comes to a rest until
		// it falls into the void
		int numSand = 0;
		while (true) {
			boolean rest = sandfall.drop(sandY, sandX, false);
			if (!rest) {break;}
			numSand++;
		}
		//sandfall.print();
		System.out.println(String.format(
			"Amount of sand without floor: %d", numSand
		));

		// Part 2: amount of sand if an infinite floor is added
		// Continue where Part 1 left off
		while (true) {
			boolean rest = sandfall.drop(sandY, sandX, true);
			if (!rest) {break;}
			numSand++;
		}
		System.out.println(String.format(
			"Amount of sand with floor: %d", numSand
		));
	}
}

