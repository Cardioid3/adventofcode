import java.io.File;
import java.util.ArrayList;
import java.util.Arrays;
import java.util.Collections;
import java.util.Iterator;
import java.util.LinkedList;
import java.util.Scanner;

import java.io.FileNotFoundException;

class Data implements Comparable<Data> {
	boolean isList = false;
	int value = 0;
	ArrayList<Data> children = new ArrayList<Data>();

	public Data() { // List
		this.isList = true;
	}
	public Data(int value) { // Integer
		this.value = value;
	}
	int size() {
		return this.isList ? this.children.size() : 1;
	}
	void append(Data child) {
		assert this.isList;
		this.children.add(child);
	}
	String string() {
		String str = "";
		if (this.isList) {
			str += "[";
			for (int i = 0; i < this.children.size(); i++) {
				if (i > 0) {str += ",";}
				str += this.children.get(i).string();
			}
			str += "]";
		} else {
			str += Integer.toString(this.value);
		}
		return str;
	}

	public int compareTo(Data rhs) {
		// Return a negative value if (this,rhs) is in order
		if (this.isList && rhs.isList) {
			// List v. list: compare elementwise until different
			int i = 0;
			while (i < this.size() &&
			       i < rhs.size()) {
				int res = this.children.get(i).compareTo(
					rhs.children.get(i)
				);
				if (res != 0) {return res;}
				i++;
			}
			// Either list has run out; smaller list must come first
			return this.size() - rhs.size();

		} else if (this.isList) {
			// List v. integer: consider rhs as a single-item list
			if (this.size() == 0) {
				// Empty list comes before size-1 list
				return -1;
			}
			// Compare it with this's first item
			int res = this.children.get(0).compareTo(rhs);
			if (res != 0) {return res;}
			// Values match; smaller list comes first
			return this.size() - 1;

		} else if (rhs.isList) {
			// Integer v. list: inverse of the above
			return -rhs.compareTo(this);

		} else {
			// Integer v. integer: compare values
			return this.value - rhs.value;
		}
	}
}

public class Day13 {

	static Data parsePacket(String line) {
		Scanner scan = new Scanner(line);
		// Split on word boundaries and whitespace
		scan.useDelimiter("\\b|\\s+");
		if (scan.hasNextInt()) {
			// Single integer value (with nothing after it)
			Data packet = new Data(scan.nextInt());
			assert !scan.hasNext();
			return packet;
		}

		// List value (must start with '[')
		assert line.charAt(0) == '[';
		LinkedList<Data> listStack = new LinkedList<Data>();
		Data currentItem = null;
		s: while (scan.hasNext()) {
			if (scan.hasNextInt()) {
				// Add integer value to current list
				int value = scan.nextInt();
				currentItem.append(new Data(value));
				continue;
			}

			// Non-integer token: parse each character
			String token = scan.next();
			for (int i = 0; i < token.length(); i++) {
				switch (token.charAt(i)) {
				case ',':
					// Value separator; no action neccesary
					break;
				case '[':
					// New child array; add to stack
					Data newItem = new Data();
					if (currentItem != null) {
						currentItem.append(newItem);
					}
					listStack.addLast(newItem);
					currentItem = newItem;
					break;
				case ']':
					// Remove from stack
					currentItem = listStack.removeLast();
					// Empty stack must mean end of input
					if (listStack.size() == 0) {
						assert i == token.length() - 1;
						assert !scan.hasNext();
						break s;
					}
					currentItem = listStack.getLast();
					break;
				default:
					// Other characters shouldn't occur
					System.out.println(String.format(
						"Error parsing token: %s", token
					));
					break;
				}
			}
		}
		// Non-empty stack means unmatched '['
		assert listStack.size() == 0;
		// Last removed item is root packet
		return currentItem;
	}

	public static void main (String[] args)
	throws FileNotFoundException {
		// Open file
		File inputFile = new File("input.txt");
		Scanner fileReader = new Scanner(inputFile);

		// Part 1: sum of indices of packet pairs that are in order
		String line;
		int packetIdx = 1;
		int packetSum = 0;
		ArrayList<Data> packets = new ArrayList<Data>();
		while (fileReader.hasNextLine()) {
			// Two lines with packets, then an empty line
			line = fileReader.nextLine();
			Data packet1 = parsePacket(line);
			assert fileReader.hasNextLine();

			line = fileReader.nextLine();
			Data packet2 = parsePacket(line);

			// Compare the two packets and add indices if in order
			int diff = packet1.compareTo(packet2);
			if (diff <= 0) {
				packetSum += packetIdx;
			}

			System.out.println(String.format(
				"Pair %d is%s in the correct order",
				packetIdx, (diff <= 0 ? "" : " NOT")
			));

			// Add the packets to the big list for Part 2
			packets.add(packet1);
			packets.add(packet2);

			if (!fileReader.hasNextLine()) {break;}
			line = fileReader.nextLine();
			assert line.equals("");
			packetIdx++;
		}
		System.out.println(String.format(
			"Sum of correct packet indices: %d", packetSum
		));
		System.out.println();

		// Part 2: multiply the (1-indexed) positions of
		// two divider packets in a sorted list of all packets
		Collections.sort(packets);
		Data[] dividerPackets = {
			parsePacket("[[2]]"),
			parsePacket("[[6]]"),
		};
		Arrays.sort(dividerPackets);
		int decoderKey = 1;

		Iterator<Data> packetIt = packets.iterator();
		Data packet = packetIt.hasNext() ? packetIt.next() : null;
		int packetIndex = 1;
		for (Data divider : dividerPackets) {
			// Move forward in the list until a packet is found
			// that should go after the current divider
			while (packet != null && packet.compareTo(divider) < 0) {
				packet = packetIt.hasNext() ? packetIt.next() : null;
				packetIndex++;
			}

			// Multiply decoder key value by this divider's index;
			// virtually add the divider into the list by incrementing index
			System.out.println(String.format(
				"Divider %s placed in position %d",
				divider.string(), packetIndex
			));
			decoderKey *= packetIndex;
			packetIndex++;
		}
		System.out.println(String.format(
			"Product of divider packet indices: %d", decoderKey
		));
	}
}

