import java.io.File;
import java.util.HashSet;
import java.util.Scanner;
import java.util.Set;

import java.io.FileNotFoundException;

public class Day3 {

	static int priority(char c) {
		// Priority is 1-26 for lowercase and 27-52 for uppercase
		if (Character.isLowerCase(c)) {
			return (int)c - 96;
		} else {
			return (int)c - 64 + 26;
		}
	}

	public static void main (String[] args)
	throws FileNotFoundException {
		// Open file
		File inputFile = new File("input.txt");
		Scanner fileReader = new Scanner(inputFile);

		// Part 1: common letter between the two halves of each rucksask
		// Part 2: common letter within each group of three elves
		int elf = 0;
		int compPriority = 0;
		int groupPriority = 0;
		Set<Character> groupInt = new HashSet<Character>();
		while (fileReader.hasNextLine()) {
			String line = fileReader.nextLine();
			int compSize = line.length() / 2;
			// Put the two halves of the string into sets
			Set<Character> comp1 = new HashSet<Character>();
			Set<Character> comp2 = new HashSet<Character>();
			for (int i = 0; i < compSize; i++) {
				comp1.add(line.charAt(i));
			}
			for (int i = compSize; i < 2*compSize; i++) {
				comp2.add(line.charAt(i));
			}

			// Find intersection of the two compartments
			Set<Character> compInt = new HashSet<Character>(comp1);
			compInt.retainAll(comp2);
			assert compInt.size() == 1;
			char c = compInt.iterator().next();
			compPriority += priority(c);

			// Find intersection for each group of three
			Set<Character> sack = new HashSet<Character>(comp1);
			sack.addAll(comp2);
			switch (elf % 3) {
			case 0:
				// New group
				groupInt.clear();
				groupInt.addAll(sack);
				break;
			case 1:
				// Intersect with group
				groupInt.retainAll(sack);
				break;
			case 2:
				// Intersect with group & get priority
				groupInt.retainAll(sack);
				assert groupInt.size() == 1;
				c = groupInt.iterator().next();
				groupPriority += priority(c);
				break;
			}

			elf++;
		}

		System.out.println(String.format("Total compartment priority: %d",
		                                 compPriority));
		System.out.println(String.format("Total group priority: %d",
		                                 groupPriority));
	}
}

