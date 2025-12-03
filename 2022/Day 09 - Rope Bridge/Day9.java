import java.io.File;
import java.lang.Math;
import java.util.ArrayList;
import java.util.HashMap;
import java.util.Scanner;

import java.io.FileNotFoundException;

class Point extends ArrayList<Integer> {
	public Point(int y, int x) {
		this.add(y);
		this.add(x);
	}
	int y() {return this.get(0);}
	int x() {return this.get(1);}
	void setY(int y) {this.set(0, y);}
	void setX(int x) {this.set(1, x);}
	void incrY(int dy) {this.setY(this.y() + dy);}
	void incrX(int dx) {this.setX(this.x() + dx);}
	Point copy() {return new Point(this.y(), this.x());}
}

class Snake {
	int length;
	ArrayList<Point> sections;
	public Snake(int length) {
		this.length = length;
		this.sections = new ArrayList<Point>(length);
		for (int i = 0; i < length; i++) {
			this.sections.add(new Point(0, 0));
		}
	}
	void move(char direction) {
		// Move the head
		int dx = 0; int dy = 0;
		switch (direction) {
			case 'U': dy = -1; break;
			case 'D': dy =  1; break;
			case 'L': dx = -1; break;
			case 'R': dx =  1; break;
		}
		Point head = this.sections.get(0);
		head.incrY(dy);
		head.incrX(dx);
		// Each tail section follows the section in front of it
		for (int i = 1; i < this.length; i++) {
			Point tail = this.sections.get(i);
			dy = 0; dx = 0;
			// If the section is more than one cell from its predecessor,
			// move it towards it (diagonally if it's a knight's move away)
			int distY = head.y() - tail.y();
			int distX = head.x() - tail.x();
			assert(Math.abs(distX) <= 2 && Math.abs(distY) <= 2);
			if (Math.abs(distY) == 2 ||
			    Math.abs(distY) == 1 && Math.abs(distX) == 2) {
				dy = distY > 0 ? 1 : -1;
			}
			if (Math.abs(distX) == 2 ||
			    Math.abs(distX) == 1 && Math.abs(distY) == 2) {
				dx = distX > 0 ? 1 : -1;
			}
			tail.incrY(dy);
			tail.incrX(dx);
			assert(Math.abs(head.y() - tail.y()) <= 0 &&
				   Math.abs(head.x() - tail.x()) <= 0);
			// Move next section with respect to this one
			head = tail;
		}
	}
	void print() {
		for (int i = 0; i < this.sections.size(); i++) {
			Point sec = this.sections.get(i);
			System.out.print(String.format(
				"%d,%d ", sec.y(), sec.x()
			));
		}
		System.out.println();
	}
}

public class Day9 {

	public static void main (String[] args)
	throws FileNotFoundException {
		// Open file
		File inputFile = new File("input.txt");
		Scanner fileReader = new Scanner(inputFile);

		// Part 1: number of spaces visited by the 2-section snake's tail
		//         after series of head movements
		// Part 2: same, for a 10-section snake
		HashMap<Point, Boolean> visited1 = new HashMap<Point, Boolean>();
		HashMap<Point, Boolean> visited2 = new HashMap<Point, Boolean>();
		Snake rope = new Snake(10);
		while (fileReader.hasNextLine()) {
			String line = fileReader.nextLine();
			char direction = line.charAt(0);
			int numSteps = Integer.parseInt(line.substring(2));
			//System.out.println(String.format("%s %d", direction, numSteps);
			for (int i = 0; i < numSteps; i++) {
				rope.move(direction);
				//rope.print();
				// The 2-snake's tail corresponds to section 1 of the 10-snake
				visited1.put(rope.sections.get(1).copy(), true);
				visited2.put(rope.sections.get(9).copy(), true);
			}
		}
		System.out.println(String.format(
			"Number of spots visited by 2-section tail: %d", visited1.size()
		));
		System.out.println(String.format(
			"Number of spots visited by 10-section tail: %d", visited2.size()
		));
	}
}

