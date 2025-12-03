import java.io.File;
import java.util.regex.Matcher;
import java.util.regex.Pattern;
import java.util.Scanner;

import java.io.FileNotFoundException;

class CRT {
	int height = 6;
	int width = 40;
	boolean[][] pixels;
	public CRT() {
		this.pixels = new boolean[height][width];
	}
	void draw(int cycle, int x) {
		int i = (cycle - 1) / this.width % this.height;
		int j = (cycle - 1) % this.width;
		// Draw thie current pixel if it overlaps with
		// the sprite (x-1, x, x+1)
		this.pixels[i][j] = (j >= x - 1 && j <= x + 1);
	}
	void print() {
		for (int i = 0; i < this.height; i++) {
			for (int j = 0; j < this.width; j++) {
				System.out.print(this.pixels[i][j] ? '#' : '.');
			}
			System.out.println();
		}
	}
}

class Signal {
	int x = 1;
	int cycle = 0;
	int strength = 0;
	CRT crt = new CRT();
	void tick() {
		this.cycle++;
		this.crt.draw(this.cycle, this.x);
		// Add to strength every (40k+20) cycles
		if (this.cycle % 40 == 20) {
			this.strength += this.cycle * this.x;
		}
	}
}

public class Day10 {

	public static void main (String[] args)
	throws FileNotFoundException {
		// Open file
		File inputFile = new File("input.txt");
		Scanner fileReader = new Scanner(inputFile);

		// Part 1: sum of signal strength at specific cycles
		Pattern addxPtn = Pattern.compile("addx (-?\\d+)");
		Pattern noopPtn = Pattern.compile("noop");
		Matcher m;
		Signal signal = new Signal();
		while (fileReader.hasNextLine()) {
			String line = fileReader.nextLine();

			m = addxPtn.matcher(line);
			if (m.matches()) {
				// Add takes two cycles; x is modified after the second
				int amt = Integer.parseInt(m.group(1));
				signal.tick();
				signal.tick();
				signal.x += amt;
				continue;
			}

			m = noopPtn.matcher(line);
			if (m.matches()) {
				// Noop takes one cycle
				signal.tick();
				continue;
			}
			System.out.println("Regex match failed: " + line);
		}
		System.out.println(String.format(
			"Total signal strength: %d", signal.strength
		));


		// Part 2: text printed on CRT
		signal.crt.print();
	}
}

