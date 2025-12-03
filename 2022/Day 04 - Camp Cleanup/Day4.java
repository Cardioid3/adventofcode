import java.io.File;
import java.lang.Integer;
import java.util.regex.Matcher;
import java.util.regex.Pattern;
import java.util.Scanner;

import java.io.FileNotFoundException;
import java.lang.NumberFormatException;

public class Day4 {

	public static void main (String[] args)
	throws FileNotFoundException, NumberFormatException {
		// Open file
		File inputFile = new File("input.txt");
		Scanner fileReader = new Scanner(inputFile);

		// Part 1: find cases where one range of numbers contains the other
		// Part 1: find all cases where ranges overlap
		Pattern rgx = Pattern.compile("(\\d+)-(\\d+),(\\d+)-(\\d+)");
		int numSubsets = 0;
		int numOverlaps = 0;
		while (fileReader.hasNextLine()) {
			String line = fileReader.nextLine();
			Matcher m = rgx.matcher(line);
			if (m.matches()) {
				int start1 = Integer.parseInt(m.group(1));
				int end1   = Integer.parseInt(m.group(2));
				int start2 = Integer.parseInt(m.group(3));
				int end2   = Integer.parseInt(m.group(4));
				if (start1 <= start2 && end2 <= end1 ||
				    start2 <= start1 && end1 <= end2) {
					numSubsets++;
				}
				if (start1 <= start2 && start2 <= end1 ||
				    start2 <= start1 && start1 <= end2) {
					numOverlaps++;
				}
			} else {
				System.out.println("Regex match failed: " + line);
			}
		}
		System.out.println(String.format("Number of ranges containing eacn other: %d",
		                                 numSubsets));
		System.out.println(String.format("Number of overlapping ranges: %d",
		                                 numOverlaps));
	}
}

