import java.io.File;
import java.util.Arrays;
import java.util.LinkedList;
import java.util.Scanner;

import java.io.FileNotFoundException;

class Item {
	long value;
	Item prev = null;
	Item next = null;

	public Item(long value) {
		this.value = value;
	}
}

class Cycle {
	// this.items remains in the original order;
	// each item's own prev and next are updated when mixing
	LinkedList<Item> items = new LinkedList<Item>();
	int length = 0;
	Item zero = null;

	void add(long value) {
		Item newItem = new Item(value);
		// Link the item to its neighbours
		// (the current bookends of the list)
		Item first = this.items.peekFirst();
		Item last = this.items.peekLast();
		newItem.next = first;
		newItem.prev = last;
		if (first != null) {
			first.prev = newItem;
		}
		if (last != null) {
			last.next = newItem;
		}
		// Append the item
		this.items.addLast(newItem);
		this.length++;
		if (value == 0L) {
			this.zero = newItem;
		}
	}
	void mix() {
		// Shift each number's position according to its own value
		for (Item item : this.items) {
			// Moves are the same if they're equivalent mod (length-1);
			// take the least absolute value, i.e. in the range
			// [-(length-1)/2, (length-1)/2)
			int value = (int)Math.floorMod(item.value, this.length - 1);
			if (value == 0) {
				// No move
				continue;
			}
			if (value > (this.length - 1)/2) {
				value -= (this.length - 1);
			}
			//System.out.println(String.format("Moving %d (%d)", item.value, value));
			// Connect its neigbours to each other
			Item next = item.next;
			Item prev = item.prev;
			next.prev = prev;
			prev.next = next;
			// Move the specified number of places in either direction
			// to find the new neighbours
			if (value > 0) {
				for (int i = 0; i < value; i++) {
					next = next.next;
				}
				prev = next.prev;
			} else {
				for (int i = 0; i > value; i--) {
					prev = prev.prev;
				}
				next = prev.next;
			}
			// Connect the item to its new neighbours
			item.next = next;
			item.prev = prev;
			next.prev = item;
			prev.next = item;
		}
	}
	long findCoordinates(int[] indices) {
		// Sum the values at specific indices relative to the value 0
		// Take indices modulo cycle length and sort
		int[] idxs = new int[indices.length];
		for (int i = 0; i < indices.length; i++) {
			idxs[i] = indices[i] % this.length;
		}
		Arrays.sort(idxs);

		// Loop to find values at indices
		Item item = this.zero;
		int i = 0;
		long sum = 0;
		for (int idx : idxs) {
			while (i < idx) {
				item = item.next;
				i++;
			}
			sum += item.value;
		}
		return sum;
	}
	Cycle copy() {
		Cycle newCycle = new Cycle();
		for (Item item : this.items) {
			newCycle.add(item.value);
		}
		return newCycle;
	}
	void print(boolean reverse) {
		Item item = this.zero;
		do {
			System.out.print(String.format("%d ", item.value));
			item = reverse ? item.prev : item.next;
		} while (item != this.zero);
		System.out.println();
	}
	void print() { this.print(false); }
}

public class Day20 {

	public static void main (String[] args)
	throws FileNotFoundException {
		// Open file
		File inputFile = new File("input.txt");
		Scanner fileReader = new Scanner(inputFile);

		// Parse list of numbers
		Cycle cycle = new Cycle();
		while (fileReader.hasNextLine()) {
			String line = fileReader.nextLine();
			int num = Integer.parseInt(line);
			cycle.add(num);
		}
		/*Example
		cycle.add(1);
		cycle.add(2);
		cycle.add(-3);
		cycle.add(3);
		cycle.add(-2);
		cycle.add(0);
		cycle.add(4);
		cycle.print();
		*/

		// Part 1: grove coordinates after one round of mixing
		Cycle cycle1 = cycle.copy();
		cycle1.mix();
		int[] coordIdx = { 1000, 2000, 3000 };
		long coordSum = cycle1.findCoordinates(coordIdx);
		System.out.println("Sum of grove coordinates after 1 round: " + coordSum);

		// Part 2: after multiplying by the key and 10 rounds of mixing
		long key = 811_589_153L;
		Cycle cycle2 = cycle.copy();
		for (Item item : cycle2.items) {
			item.value *= key;
		}
		for (int i = 0; i < 10; i++) {
			cycle2.mix();
		}
		coordSum = cycle2.findCoordinates(coordIdx);
		System.out.println("Sum of grove coordinates after 10 rounds: " + coordSum);
	}
}
