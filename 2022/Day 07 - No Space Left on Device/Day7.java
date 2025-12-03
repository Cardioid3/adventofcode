import java.io.File;
import java.util.HashMap;
import java.util.Iterator;
import java.util.LinkedList;
import java.util.regex.Matcher;
import java.util.regex.Pattern;
import java.util.Scanner;

import java.io.FileNotFoundException;

class Item {
	boolean isDir;
	String name;
	int size;
	HashMap<String, Item> children;
	Item parent;
	public Item(Item parent, boolean isDir, String name, int size) {
		this.isDir = isDir;
		this.name = name;
		this.size = size;
		if (parent != null) {
			assert(parent.isDir);
			this.parent = parent;
			this.parent.children.put(name, this);
		}
		if (isDir) {
			this.children = new HashMap<String, Item>();
		} else {
			// Add the file's size to all ancestor folders
			while (parent != null) {
				parent.size += size;
				parent = parent.parent;
			}
		}
	}
	ItemIter iterator() {
		return new ItemIter(this);
	}
	void print(String indent) {
		System.out.println(String.format(
			"%s- %s %s [%d]", indent,
			(this.isDir ? "dir" : "file"),
			this.name, this.size
		));
		if (this.isDir) {
			indent += "  ";
			for (Item child : this.children.values()) {
				child.print(indent);
			}
		}
	}
	void print() {this.print("");}
}

class ItemIter {
	LinkedList<Item> dirStack;
	LinkedList<Iterator<String>> iterStack;
	public ItemIter(Item root) {
		assert(root.isDir);
		this.dirStack = new LinkedList<Item>();
		this.dirStack.addLast(root);
		this.iterStack = new LinkedList<Iterator<String>>();
		this.iterStack.addLast(root.children.keySet().iterator());
	}
	Item next() {
		Item currentDir = dirStack.getLast();
		Iterator<String> currentIter = iterStack.getLast();
		if (currentIter.hasNext()) {
			Item next = currentDir.children.get(
				currentIter.next());
			if (next.isDir) {
				// Dir found; move in
				this.dirStack.addLast(next);
				this.iterStack.addLast(next.children.keySet().iterator());
			}
			return next;
		}
		// Dir exhausted; move out
		this.dirStack.removeLast();
		this.iterStack.removeLast();
		if (this.dirStack.size() == 0) {
			// Done
			return null;
		}
		// Return next item in parent dir
		return this.next();
	}
}

public class Day7 {

	public static void main (String[] args)
	throws FileNotFoundException {
		// Open file
		File inputFile = new File("input.txt");
		Scanner fileReader = new Scanner(inputFile);

		Pattern cdPtn = Pattern.compile("\\$ cd (.+)");
		Pattern lsPtn = Pattern.compile("\\$ ls");
		Pattern itemPtn = Pattern.compile("(\\d+|dir) (.+)");

		// Parse file to construct directory tree
		Item root = new Item(null, true, "/", 0);
		Item currentDir = root;
		String line = fileReader.nextLine();

		while (fileReader.hasNextLine()) {
			Matcher m = lsPtn.matcher(line);
			if (m.matches()) {
				// List directory contents
				// Following lines are folders/files
				while (fileReader.hasNextLine()) {
					line = fileReader.nextLine();
					Matcher mi = itemPtn.matcher(line);
					if (mi.matches()) {
						// Add item
						boolean isDir = mi.group(1).equals("dir");
						String name = mi.group(2);
						int size = isDir ? 0 : Integer.parseInt(mi.group(1));
						new Item(currentDir, isDir, name, size);
					} else {
						// End of list
						break;
					}
				}
				// Next command already read
				continue;
			}

			m = cdPtn.matcher(line);
			if (m.matches()) {
				// Change directory
				String name = m.group(1);
				if (name.equals("/")) {
					currentDir = root;
				} else if (name.equals("..")) {
					currentDir = currentDir.parent;
				} else {
					currentDir = currentDir.children.get(name);
				}
				assert(currentDir != null);
			}

			line = fileReader.nextLine();
		}

		root.print();
		System.out.println(String.format(
			"Total memory in use: %d", root.size
		));

		// Part 1: sum the size of all folders under 100K
		// Part 2: find the smallest folder that would bring the
		//         total size under 40M if deleted
		
		int maxSize = 100_000;
		int minSize = root.size - 40_000_000;
		int totalOverMaxSize = 0;
		Item smallestOverMinSize = root;

		ItemIter it = root.iterator();
		Item item = it.next();
		while (item != null) {
			if (item.isDir) {
				if (item.size <= maxSize) {
					//System.out.println(String.format(
					//	"%s has size %d", item.name, item.size
					//));
					totalOverMaxSize += item.size;
				}
				if (item.size >= minSize &&
				    item.size < smallestOverMinSize.size) {
					smallestOverMinSize = item;
				}
			}
			item = it.next();
		}
		System.out.println(String.format(
			"Total size of deletable folders: %d", totalOverMaxSize
		));
		System.out.println(String.format(
			"Smallest deletable folder: %s [%d]",
			smallestOverMinSize.name, smallestOverMinSize.size
		));
	}
}

