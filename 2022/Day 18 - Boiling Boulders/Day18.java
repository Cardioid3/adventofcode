import java.io.File;
import java.util.LinkedList;
import java.util.regex.Matcher;
import java.util.regex.Pattern;
import java.util.Scanner;

import java.io.FileNotFoundException;

class Droplet {
	// Stored as a 2D array of ints, with a bit
	// for each cube position in the third axis
	int xSize = 0;
	int ySize = 0;
	int zSize = 0;
	int[][] xLines;
	static int[][] conn4 = {
		{-1, 0}, {0, 1}, {1, 0}, {0, -1}
	};

	public Droplet(int xSize, int ySize, int zSize) {
		this.xSize = xSize;
		this.ySize = ySize;
		this.zSize = zSize;
		this.xLines = new int[ySize][zSize];
		// Check if coords fit in an int
		assert xSize <= 31;
	}
	void addCube(int x, int y, int z) {
		this.xLines[y][z] |= (1 << x);
	}
	int getArea() {
		// Every cube adds 6 area; every pair of adjacent cubes
		// subtracts 2. Use bitwise AND to find adjacent cubes;
		// use Hamming weight (bitCount) to count cubes or pairs
		int area = 0;
		for (int y = 0; y < this.ySize; y++) {
			for (int z = 0; z < this.zSize; z++) {
				int line = this.xLines[y][z];
				area += 6*Integer.bitCount(line);
				// Find connections along x axis by
				// finding adjacent 1 bits in (y,z)
				int xAdj = line & (line >>> 1);
				area -= 2*Integer.bitCount(xAdj);
				if (y > 0) {
					// Find connections along y axis by
					// comparing lines at (y,z) and (y-1,z)
					int line2 = this.xLines[y - 1][z];
					int yAdj = line & line2;
					area -= 2*Integer.bitCount(yAdj);
				}
				if (z > 0) {
					// Find connections along z axis by
					// comparing lines at (y,z) and (y,z-1)
					int line2 = this.xLines[y][z - 1];
					int zAdj = line & line2;
					area -= 2*Integer.bitCount(zAdj);
				}
			}
		}
		return area;
	}
	private void floodFillLine(int[][] steam, int y, int z,
	                           LinkedList<int[]> lineStack) {
		// Turn non-steam air cells into steam if they
		// border steam cells in this line
		int dropletLine = this.xLines[y][z];
		int steamLine = steam[y][z];
		// Fill neighbours within this line
		int newSteam;
		do {
			int fillLeft = (~steamLine & ~dropletLine) & (steamLine << 1);
			int fillRight = (~steamLine & ~dropletLine) & (steamLine >> 1);
			newSteam = fillLeft | fillRight;
			steamLine |= newSteam;
		} while (newSteam != 0);
		steam[y][z] = steamLine;

		// Compare with neighbouring lines
		for (int[] dydz : conn4) {
			int y2 = y + dydz[0];
			int z2 = z + dydz[1];
			if (y2 >= 0 && y2 < this.ySize && z2 >= 0 && z2 < this.zSize) {
				int dropletLine2 = this.xLines[y2][z2];
				int steamLine2 = steam[y2][z2];
				newSteam = (~steamLine2 & ~dropletLine2) & steamLine;
				if (newSteam != 0) {
					steam[y2][z2] |= newSteam;
					lineStack.addLast(new int[] {y2, z2});
				}
			}
		}
	}
	void removePockets() {
		// Find cells reachable by steam from the grid edges
		int[][] steam = new int[this.ySize][this.zSize];
		int fullLine = (1 << this.xSize) - 1;       // 111...111
		int edgeLine = (1 << (this.xSize - 1)) + 1; // 100...001
		// Do a full pass, and keep a list of lines to recheck
		LinkedList<int[]> lineStack = new LinkedList<int[]>();
		for (int y = 0; y < this.ySize; y++) {
			for (int z = 0; z < this.zSize; z++) {
				// Find air cells directly against grid edge
				boolean isEdge = (y == 0 || y == this.ySize - 1 ||
				                  z == 0 || z == this.zSize - 1);
				if (isEdge) {
					steam[y][z] |= fullLine & ~this.xLines[y][z];
				} else {
					steam[y][z] |= edgeLine & ~this.xLines[y][z];
				}
				this.floodFillLine(steam, y, z, lineStack);
			}
		}
		// Work through the stack
		while (lineStack.size() > 0) {
			int[] yz = lineStack.removeLast();
			this.floodFillLine(steam, yz[0], yz[1], lineStack);
		}
		// The new droplet is the complement of the steam
		for (int y = 0; y < this.ySize; y++) {
			for (int z = 0; z < this.zSize; z++) {
				this.xLines[y][z] = ~steam[y][z] & fullLine;
			}
		}
	}
}

public class Day18 {

	public static void main (String[] args)
	throws FileNotFoundException {
		// Open file
		File inputFile = new File("input.txt");
		Scanner fileReader = new Scanner(inputFile);

		// Find the bounds of the droplet
		Pattern ptn = Pattern.compile("(\\d+),(\\d+),(\\d+)");
		int minX = Integer.MAX_VALUE; int maxX = Integer.MIN_VALUE;
		int minY = Integer.MAX_VALUE; int maxY = Integer.MIN_VALUE;
		int minZ = Integer.MAX_VALUE; int maxZ = Integer.MIN_VALUE;
		while (fileReader.hasNextLine()) {
			String line = fileReader.nextLine();
			Matcher m = ptn.matcher(line);
			if (m.matches()) {
				int x = Integer.parseInt(m.group(1));
				int y = Integer.parseInt(m.group(2));
				int z = Integer.parseInt(m.group(3));
				minX = Math.min(minX, x); maxX = Math.max(maxX, x);
				minY = Math.min(minY, y); maxY = Math.max(maxY, y);
				minZ = Math.min(minZ, z); maxZ = Math.max(maxZ, z);
			} else {
				System.out.println("Unmatched line: " + line);
			}
		}
		int xSize = maxX - minX + 1;
		int ySize = maxY - minY + 1;
		int zSize = maxZ - minZ + 1;
		Droplet droplet = new Droplet(xSize, ySize, zSize);
		System.out.println(String.format(
			"Droplet size: %d x %d x %d", xSize, ySize, zSize
		));

		// Reread the file and construct the droplet
		fileReader = new Scanner(inputFile);
		while (fileReader.hasNextLine()) {
			String line = fileReader.nextLine();
			Matcher m = ptn.matcher(line);
			if (m.matches()) {
				int x = Integer.parseInt(m.group(1)) - minX;
				int y = Integer.parseInt(m.group(2)) - minY;
				int z = Integer.parseInt(m.group(3)) - minZ;
				droplet.addCube(x, y, z);
			}
		}

		// Part 1: surface area of a compound of 1x1x1 cubes
		int area = droplet.getArea();
		System.out.println(String.format(
			"Droplet surface area: %d", area
		));

		// Part 2: find surface area, excluding air pockets
		droplet.removePockets();
		area = droplet.getArea();
		System.out.println(String.format(
			"Droplet surface area after removing air pockets: %d", area
		));
	}
}

