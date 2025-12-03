import java.io.File;
import java.util.ArrayList;
import java.util.Arrays;
import java.util.HashMap;
import java.util.Iterator;
import java.util.regex.Matcher;
import java.util.regex.Pattern;
import java.util.Scanner;

import java.io.FileNotFoundException;

class Throw {
	long item;
	int toMonkey;
	public Throw(long item, int toMonkey) {
		this.item = item;
		this.toMonkey = toMonkey;
	}
}

class Monkey {
	int id;
	ArrayList<Long> items;
	int[] operation = {0, 0, 0}; // quadratic function coefficients
	int[] test = {0, 0, 0}; // modulo, monkey if true, monkey if false
	int numInspections = 0;
	public Monkey(int id) {
		this.id = id;
	}
	Monkey copy() {
		Monkey monkey = new Monkey(this.id);
		monkey.items = (ArrayList<Long>)this.items.clone();
		monkey.operation = this.operation;
		monkey.test = this.test;
		return monkey;
	}
	Throw process(long item, boolean divideWorry, int mainModulus) {
		this.numInspections++;
		// Apply operation
		item = this.operation[0]
		     + this.operation[1] * item
		     + this.operation[2] * item * item;
		if (divideWorry) {
			// Part 1: Divide by 3
			item = Math.floorDiv(item, 3);
		} else {
			// Part 2: take modulus to avoid values blowing up
			// (modulo may give wrong results when combined with division)
			item = Math.floorMod(item, mainModulus);
		}
		// Divisibility determines which monkey the item goes to
		boolean divisible = item % this.test[0] == 0;
		int nextMonkey = divisible ? this.test[1] : this.test[2];
		// Return new value and monkey
		return new Throw(item, nextMonkey);
	}
	void print() {
		System.out.print(String.format(
			"Monkey %d - %d inspected, items: [",
			this.id, this.numInspections
		));
		for (int i = 0; i < this.items.size(); i++) {
			if (i > 0) {System.out.print(',');}
			System.out.print(this.items.get(i));
		}
		System.out.print(String.format(
			"]; operation: [%d,%d,%d], test: [%d,%d,%d]",
			this.operation[0], this.operation[1], this.operation[2],
			this.test[0], this.test[1], this.test[2]
		));
		System.out.println();
	}
}

public class Day11 {
	static Pattern monkeyPtn = Pattern.compile("Monkey (\\d+):");
	static Pattern attrPtn = Pattern.compile("  ([^:]+): (.+)");
	static Pattern opPtn = Pattern.compile("new\\s*=\\s*(.+)");
	static Pattern[] opTermPtns = { // constant, linear & quadratic terms
		Pattern.compile("(\\d+)"),
		Pattern.compile("old(?:\\s*\\*\\s*(\\d+))?"),
		Pattern.compile("old\\s*\\*\\s*old(?:\\s*\\*\\s*(\\d+))?")
	};
	static Pattern testPtn = Pattern.compile("divisible by (\\d+)");
	static Pattern testCasePtn = Pattern.compile("    If (true|false): throw to monkey (\\d+)");

	static ArrayList<Long> parseItems(String list) {
		String[] nums = list.split(",\\s*");
		ArrayList<Long> items = new ArrayList<Long>(nums.length);
		for (int i = 0; i < nums.length; i++) {
			items.add(Long.parseLong(nums[i]));
		}
		return items;
	}

	static int[] parseOperation(String eq) {
		// Parse quadratic equation coefficients from string
		int[] coefs = {0, 0, 0};
		String[] terms = eq.split("\\s*\\+\\s*");
		Matcher m;
		t: for (String term : terms) {
			for (int i = 0; i < 3; i++) {
				m = opTermPtns[i].matcher(term);
				if (m.matches()) {
					// Missing coefficient -> 1
					int coef = m.group(1) == null ? 1 :
						Integer.parseInt(m.group(1));
					coefs[i] += coef;
					continue t;
				}
			}
			System.out.println("Equation term match failed: " + term);
		}
		return coefs;
	}

	static void goRound(ArrayList<Monkey> monkeys, boolean divideWorry,
	                    int mainModulus) {
		// One round of monkeys throwing their items around
		for (int i = 0; i < monkeys.size(); i++) {
			Monkey monkey = monkeys.get(i);
			for (int j = 0; j < monkey.items.size(); j++) {
				// Process item
				long item = monkey.items.get(j);
				Throw res = monkey.process(item, divideWorry, mainModulus);
				// Throw to another monkey
				monkey.items.remove(j);
				j--;
				monkeys.get(res.toMonkey).items.add(res.item);
				/*System.out.println(String.format(
					"Monkey %d inspects %d and throws %d to monkey %d",
					i, item, res.item, res.newMonkey
				));*/
			}
		}
	}

	static int[] topInspections(ArrayList<Monkey> monkeys, int num) {
		// Find the top N values for numInspections
		int[] top = new int[num];
		for (int i = 0; i < monkeys.size(); i++) {
			int count = monkeys.get(i).numInspections;
			if (count > top[0]) {
				// reaches top N; replace #N and sort
				top[0] = count;
				Arrays.sort(top);
			}
		}
		return top;
	}

	static int lcm(int a, int b) {
		// Least common multiple = product / greatest common divisor
		// Euclidean algorithm
		int ea = Math.max(a, b); int eb = Math.min(a, b);
		assert eb > 0;
		while (eb > 0) {
			int et = eb;
			eb = Math.floorMod(ea, eb);
			ea = et;
		}
		return a * (b / ea);
	}

	public static void main (String[] args)
	throws FileNotFoundException {
		// Open file
		File inputFile = new File("input.txt");
		Scanner fileReader = new Scanner(inputFile);

		// Parse monkeys
		ArrayList<Monkey> startMonkeys = new ArrayList<Monkey>();
		int monkeyId = 0;
		int mainModulus = 1;
		String line = fileReader.nextLine();
		Matcher m;
		while (fileReader.hasNextLine()) {
			// New monkey
			m = monkeyPtn.matcher(line);
			if (!m.matches()) {
				System.out.println("Monkey match failed: " + line);
				break;
			}
			assert Integer.parseInt(m.group(1)) == monkeyId;
			Monkey monkey = new Monkey(monkeyId);
			startMonkeys.add(monkey);

			// Monkey attributes
			line = fileReader.nextLine();
			m = attrPtn.matcher(line);
			while (m.matches()) {
				String attrName = m.group(1);
				String attrValue = m.group(2);
				switch (attrName) {
				case "Starting items":
					// List of items
					monkey.items = parseItems(attrValue);
					break;
				case "Operation":
					// Operation function
					m = opPtn.matcher(attrValue);
					if (!m.matches()) {
						System.out.println("Operation match failed: " + line);
						break;
					}
					monkey.operation = parseOperation(m.group(1));
					break;
				case "Test":
					// Divisibility condition
					m = testPtn.matcher(attrValue);
					if (!m.matches()) {
						System.out.println("Test match failed: " + line);
						break;
					}
					monkey.test[0] = Integer.parseInt(m.group(1));
					// True and false cases on next lines
					line = fileReader.nextLine();
					m = testCasePtn.matcher(line);
					while (m.matches()) {
						switch (m.group(1)) {
						case "true":
							monkey.test[1] = Integer.parseInt(m.group(2));
							break;
						case "false":
							monkey.test[2] = Integer.parseInt(m.group(2));
							break;
						}
						if (!fileReader.hasNextLine()) {break;}
						line = fileReader.nextLine();
						m = testCasePtn.matcher(line);
					}
					break;
				default:
					System.out.println("Unknown attribute: " + line);
				}

				if (!fileReader.hasNextLine()) {break;}
				line = fileReader.nextLine();
				m = attrPtn.matcher(line);
			}

			// Find the LCM of all modulo checks to keep worry levels low
			mainModulus = lcm(mainModulus, monkey.test[0]);

			// Newline before next monkey
			while (line.equals("")) {
				line = fileReader.nextLine();
				if (!fileReader.hasNextLine()) {break;}
			}
			monkeyId++;
		}

		// Print monkey list
		for (int i = 0; i < startMonkeys.size(); i++) {
			startMonkeys.get(i).print();
		}
		System.out.println(String.format("Main modulus: %d", mainModulus));

		// Part 1: product of two most active monkeys after 20 rounds
		// Copy monkey list & start
		ArrayList<Monkey> monkeys = new ArrayList<Monkey>(startMonkeys.size());
		for (int i = 0; i < startMonkeys.size(); i++) {
			monkeys.add(startMonkeys.get(i).copy());
		}
		int numRounds = 20;
		for (int round = 0; round < numRounds; round++) {
			goRound(monkeys, true, mainModulus);
		}
		System.out.println("");
		System.out.println(String.format("After %d rounds:", numRounds));
		for (int i = 0; i < monkeys.size(); i++) {
			monkeys.get(i).print();
		}
		// Find top 2
		int[] mostInspections = topInspections(monkeys, 2);
		System.out.println(String.format(
			"Product of top 2 monkeys: %d",
			(mostInspections[0] * mostInspections[1])
		));

		// Part 2: same, but after 10.000 rounds without dividing by 3
		// Copy monkey list & start
		monkeys = new ArrayList<Monkey>(startMonkeys.size());
		for (int i = 0; i < startMonkeys.size(); i++) {
			monkeys.add(startMonkeys.get(i).copy());
		}
		numRounds = 10_000;
		for (int round = 0; round < numRounds; round++) {
			goRound(monkeys, false, mainModulus);
		}
		System.out.println("");
		System.out.println(String.format("After %d rounds without dividing:", numRounds));
		for (int i = 0; i < monkeys.size(); i++) {
			monkeys.get(i).print();
		}
		// Find top 2
		mostInspections = topInspections(monkeys, 2);
		System.out.println(String.format(
			"Product of top 2 monkeys: %d",
			((long)mostInspections[0] * (long)mostInspections[1])
		));
	}
}
