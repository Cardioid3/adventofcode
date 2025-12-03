import java.io.BufferedReader;
import java.io.File;
import java.io.FileReader;
import java.util.LinkedList;

import java.io.IOException;

class Run {
	int runLength;
	LinkedList<Character> values;
	LinkedList<Boolean> dupes;
	boolean unique;
	public Run(int runLength) {
		this.runLength = runLength;
		this.values = new LinkedList<Character>();
		this.dupes = new LinkedList<Boolean>();
		this.unique = false;
	}
	void add(char value) {
		// Keep only the last N items
		if (this.values.size() >= this.runLength) {
			this.values.removeFirst();
			this.dupes.removeFirst();
		}
		// Check if any of the previous N-1 chars match the new one,
		// and mark them as dupes (don't mark the new value itself, so
		// isDupe remains correct as values drop off from the front)
		boolean anyDupes = false;
		for (int i = 0; i < this.values.size(); i++) {
			anyDupes |= this.dupes.get(i);
			if (value == this.values.get(i)) {
				this.dupes.set(i, true);
				anyDupes = true;
			}
		}
		this.values.addLast(value);
		this.dupes.addLast(false);

		// Check if there are N distinct values
		this.unique = !anyDupes && this.values.size() == runLength;
	}
	String string() {
		String s = "";
		for (int i = 0; i < this.values.size(); i++) {
			s += this.values.get(i);
		}
		return s;
	}
}

public class Day6 {

	public static void main (String[] args)
	throws IOException {
		// Open file
		File inputFile = new File("input.txt");
		BufferedReader fileReader = new BufferedReader(
			new FileReader(inputFile));

		// Part 1: find first run of four consecutive distinct letters
		// Part 2: same, but for a run of 14
		Run run1 = new Run(4);
		Run run2 = new Run(14);
		int numChars = 0;
		int c = 0;
		while ((c = fileReader.read()) != -1) {
			numChars++;
			if (!run1.unique) {
				run1.add((char)c);
				if (run1.unique) {
					System.out.println(String.format(
						"Run of %d found: %s after %d characters",
						run1.runLength, run1.string(), numChars
					));
				}
			}
			if (!run2.unique) {
				run2.add((char)c);
				if (run2.unique) {
					System.out.println(String.format(
						"Run of %d found: %s after %d characters",
						run2.runLength, run2.string(), numChars
					));
					// Can stop, since a unique run of 4 must
					// come before a run of 14
					break;
				}
			}
		}
	}
}

