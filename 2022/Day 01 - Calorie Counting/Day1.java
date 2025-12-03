import java.io.File;
import java.lang.Integer;
import java.util.Arrays;
import java.util.Scanner;

import java.io.FileNotFoundException;
import java.lang.NumberFormatException;

class TopCalories {
	int maxCals = 0;
	int[] top3Cals = {0, 0, 0}; // in ascending order

	void addElf(int elfIdx, int elfCals) {
		System.out.println(String.format("Elf %d has %d calories",
		                                 elfIdx, elfCals));
		if (elfCals > this.maxCals) {
			this.maxCals = elfCals;
		}
		if (elfCals > this.top3Cals[0]) {
			this.top3Cals[0] = elfCals;
			Arrays.sort(this.top3Cals);
		}
	}
}

public class Day1 {

	public static void main (String[] args)
	throws FileNotFoundException, NumberFormatException {
		// Open file
		File inputFile = new File("input.txt");
		Scanner fileReader = new Scanner(inputFile);

		// Part 1: find highest calorie count among elves
		// Part 2: sum the top 3 highest calorie counts
		TopCalories top = new TopCalories();
		int elfIdx = 0;
		int elfCals = 0;
		while (fileReader.hasNextLine()) {
			String line = fileReader.nextLine();
			if (line.length() == 0) {
				// Double newline: next elf
				top.addElf(elfIdx, elfCals);
				elfIdx++;
				elfCals = 0;
				continue;
			}
			
			int cals = Integer.parseInt(line);
			elfCals += cals;
		}
		top.addElf(elfIdx, elfCals);

		int top3Sum = 0;
		for (int cals : top.top3Cals) {top3Sum += cals;}

		System.out.println(String.format("Highest calorie count: %d", top.maxCals));
		System.out.println(String.format("Sum of top 3 calorie counts: %d", top3Sum));
	}
}

