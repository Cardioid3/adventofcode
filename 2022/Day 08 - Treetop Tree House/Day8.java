import java.io.File;
import java.lang.Math;
import java.util.ArrayList;
import java.util.Scanner;

import java.io.FileNotFoundException;

class Tree {
	byte height; // 8-bit int
	boolean visible = false;
	public Tree(byte height) {
		this.height = height;
	}
}

public class Day8 {

	public static void main (String[] args)
	throws FileNotFoundException {
		// Open file
		File inputFile = new File("input.txt");
		Scanner fileReader = new Scanner(inputFile);

		// Populate the grid
		ArrayList<ArrayList<Tree>> forest = new ArrayList<ArrayList<Tree>>();
		int height = 0;
		int width = 0;
		while (fileReader.hasNextLine()) {
			String line = fileReader.nextLine();
			ArrayList<Tree> row = new ArrayList<Tree>(line.length());
			for (int j = 0; j < line.length(); j++) {
				byte h = Byte.parseByte(line.substring(j, j+1));
				row.add(new Tree(h));
			}
			forest.add(row);
			// Make sure all rows have equal size
			assert(width == 0 || width == line.length());
			width = Math.max(width, line.length());
			height++;
		}
		System.out.println(String.format(
			"Forest mapped: %d by %d trees", height, width
		));

		// Part 1: number of visible trees (higher than any tree
		//         on a line from it to the edge of the grid)
		int numVisible = 0;
		// Horizontal
		for (int i = 0; i < height; i++) {
			ArrayList<Tree> row = forest.get(i);
			// From left edge
			byte highest = 0;
			for (int j = 0; j < width; j++) {
				Tree tree = row.get(j);
				if (j == 0 || tree.height > highest) {
					// Make tree visible; only increment count
					// if it wasn't already set to visible
					numVisible += (tree.visible ? 0 : 1);
					tree.visible = true;
					highest = tree.height;
				}
			}
			// From right edge
			// Stopping at the previously determined highest tree isn't
			// enough, because tied highest trees would be missed
			highest = 0;
			for (int j = width - 1; j >= 0; j--) {
				Tree tree = row.get(j);
				if (j == width - 1 || tree.height > highest) {
					numVisible += (tree.visible ? 0 : 1);
					tree.visible = true;
					highest = tree.height;
				}
			}
		}
		// Vertical
		for (int j = 0; j < width; j++) {
			// From top edge
			byte highest = 0;
			for (int i = 0; i < height; i++) {
				Tree tree = forest.get(i).get(j);
				if (i == 0 || tree.height > highest) {
					numVisible += (tree.visible ? 0 : 1);
					tree.visible = true;
					highest = tree.height;
				}
			}
			// From bottom edge
			highest = 0;
			for (int i = height - 1; i >= 0; i--) {
				Tree tree = forest.get(i).get(j);
				if (i == height - 1 || tree.height > highest) {
					numVisible += (tree.visible ? 0 : 1);
					tree.visible = true;
					highest = tree.height;
				}
			}
		}
		System.out.println(String.format(
			"Number of visible trees: %d", numVisible
		));

		// Part 2: highest product of visible trees from one tree
		int[] bestPosition = {-1, -1};
		int highestScore = 0;
		for (int i = 0; i < height; i++) {
			ArrayList<Tree> row = forest.get(i);
			for (int j = 0; j < width; j++) {
				int score = 1;
				int h = row.get(j).height;
				// Go left until edge or tree at least as tall
				int jj =  j;
				while (jj > 0) {
					jj--;
					if (row.get(jj).height >= h) {break;}
				}
				score *= (j - jj);
				if (score == 0) {continue;}
				// Right
				jj = j;
				while (jj < width - 1) {
					jj++;
					if (row.get(jj).height >= h) {break;}
				}
				score *= (jj - j);
				if (score == 0) {continue;}
				// Up
				int ii =  i;
				while (ii > 0) {
					ii--;
					if (forest.get(ii).get(j).height >= h) {break;}
				}
				score *= (i - ii);
				if (score == 0) {continue;}
				// Down
				ii = i;
				while (ii < height - 1) {
					ii++;
					if (forest.get(ii).get(j).height >= h) {break;}
				}
				score *= (ii - i);

				if (score > highestScore) {
					bestPosition[0] = i;
					bestPosition[1] = j;
					highestScore = score;
				}
			}
		}
		System.out.println(String.format(
			"Best treehouse spot: (%d,%d) with scenic score %d",
			bestPosition[0], bestPosition[1], highestScore
		));
	}
}

