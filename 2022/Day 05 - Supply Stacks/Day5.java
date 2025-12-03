import java.io.File;
import java.util.HashMap;
import java.util.Iterator;
import java.util.LinkedList;
import java.util.regex.Matcher;
import java.util.regex.Pattern;
import java.util.Scanner;

import java.io.FileNotFoundException;

public class Day5 {

	static void printCrates(HashMap<String, Integer> stackFromName,
	                        LinkedList<LinkedList<String>> stacks) {
		Iterator<String> stackNames = stackFromName.keySet().iterator();
		while (stackNames.hasNext()) {
			String stackName = stackNames.next();
			System.out.print(stackName + ":");
			int stackIdx = stackFromName.get(stackName);
			Iterator<String> crates = stacks.get(stackIdx).iterator();
			while (crates.hasNext()) {
				String crate = crates.next();
				System.out.print(" [" + crate + "]");
			}
			System.out.println();
		}
}

	public static void main (String[] args)
	throws FileNotFoundException {
		// Open file
		File inputFile = new File("input.txt");
		Scanner fileReader = new Scanner(inputFile);

		int colWidth = 4;
		Pattern cratePtn = Pattern.compile("\\[(\\w)\\]");
		Pattern stackPtn = Pattern.compile("\\w+");
		Pattern movePtn = Pattern.compile("move (\\d+) from (\\w+) to (\\w+)");

		// Crates
		LinkedList<LinkedList<String>> stacks1 = new LinkedList<LinkedList<String>>();
		String line = "";
		while (fileReader.hasNextLine()) {
			line = fileReader.nextLine();
			Matcher m = cratePtn.matcher(line);
			// Find all matches of the create pattern; break if none
			if (!m.find()) {
				break;
			}
			do {
				String crate = m.group(1);
				int stackIdx = m.start() / colWidth;
				// Add crate to stack, creating stacks if necessary
				while (stacks1.size() <= stackIdx) {
					stacks1.add(new LinkedList<String>());
				}
				stacks1.get(stackIdx).addFirst(crate);
			} while (m.find());
		}
		// Stack names
		Matcher m = stackPtn.matcher(line);
		HashMap<String, Integer> stackFromName = new HashMap<String, Integer>();
		while (m.find()) {
			int stackIdx = m.start() / colWidth;
			stackFromName.put(m.group(), stackIdx);
		}
		// Empty line
		assert fileReader.nextLine() == "";

		System.out.println("Initial state:");
		printCrates(stackFromName, stacks1);

		// Crate moves
		// Part 1: crates move one by one (reversing their order)
		// Part 2: crates move as a group

		// Copy starting stacks
		LinkedList<LinkedList<String>> stacks2 = new LinkedList<LinkedList<String>>();
		for (int i = 0; i < stacks1.size(); i++) {
			stacks2.add(new LinkedList<String>(stacks1.get(i)));
		}
		while (fileReader.hasNextLine()) {
			line = fileReader.nextLine();
			m = movePtn.matcher(line);
			if (m.matches()) {
				int numCrates = Integer.parseInt(m.group(1));
				int fromStack = stackFromName.get(m.group(2));
				int toStack = stackFromName.get(m.group(3));
				LinkedList<String> crateGroup = new LinkedList<String>();
				for (int i = 0; i < numCrates; i++) {
					// Part 1
					String crate = stacks1.get(fromStack).removeLast();
					stacks1.get(toStack).addLast(crate);
					// Part 2
					crate = stacks2.get(fromStack).removeLast();
					crateGroup.addFirst(crate);
				}
				stacks2.get(toStack).addAll(crateGroup);
				//System.out.println(line);
				//printCrates(stackFromName, stacks1);
				//printCrates(stackFromName, stacks2);
			} else {
				System.out.println("Regex match failed: " + line);
			}
		}
		System.out.println("Final state (9000):");
		printCrates(stackFromName, stacks1);
		System.out.println("Final state (9001):");
		printCrates(stackFromName, stacks2);
		
		// Concatenate topmost creates
		String top1 = "";
		for (int i = 0; i < stacks1.size(); i++) {
			String crate = stacks1.get(i).getLast();
			top1 += crate;
		}
		String top2 = "";
		for (int i = 0; i < stacks2.size(); i++) {
			String crate = stacks2.get(i).getLast();
			top2 += crate;
		}
		System.out.println("Topmost creates (9000): " + top1);
		System.out.println("Topmost creates (9001): " + top2);
	}
}

