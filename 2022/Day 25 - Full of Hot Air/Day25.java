import java.io.File;
import java.util.ArrayList;
import java.util.Scanner;

import java.io.FileNotFoundException;

public class Day25 {
	static int fromB5(char digit) {
		switch (digit) {
			case '-': return -1;
			case '=': return -2;
			default: return (int)(digit - '0');
		}
	}
	static String toB5(int digit) {
		assert digit >= -2 && digit <= 2;
		switch (digit) {
			case -1: return "-";
			case -2: return "=";
			default: return Integer.toString(digit);
		}
	}

	public static void main (String[] args)
	throws FileNotFoundException {
		// Open file
		File inputFile = new File("input.txt");
		Scanner fileReader = new Scanner(inputFile);

		// Part 1: sum of numbers in balanced base-5
		// Store sum as a list of digits (least significant digit first)
		ArrayList<Integer> sum = new ArrayList<Integer>();
		sum.add(0);
		
		while (fileReader.hasNextLine()) {
			String line = fileReader.nextLine();
			// Add digits (least significant digit first)
			int i = line.length() - 1;
			int place = 0;
			int carry = 0;
			while (i >= 0 || carry != 0) {
				// New sum digit = sum digit + input digit + carry
				int sumDigit = carry;
				if (place < sum.size()) {
					sumDigit += sum.get(place);
				}
				if (i >= 0) {
					sumDigit += fromB5(line.charAt(i));
				}
				// Carry any overflow to the next digit
				carry = 0;
				while (sumDigit > 2) {
					sumDigit -= 5;
					carry++;
				}
				while (sumDigit < -2) {
					sumDigit += 5;
					carry--;
				}
				// Set or add new sum digit
				if (place < sum.size()) {
					sum.set(place, sumDigit);
				} else {
					sum.add(sumDigit);
				}
				i--;
				place++;
			}
		}

		// Print the sum (most significant digit first)
		System.out.print("Total fuel in balanced base 5: ");
		boolean leadingZeroes = true;
		for (int i = sum.size() - 1; i >= 0; i--) {
			// Skip zeroes before a non-zero digit is found
			if (leadingZeroes && sum.get(i) == 0) {
				continue;
			}
			System.out.print(toB5(sum.get(i)));
			leadingZeroes = false;
		}

	}
}
