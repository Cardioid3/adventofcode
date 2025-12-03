import java.io.File;
import java.util.HashMap;
import java.util.Scanner;

import java.io.FileNotFoundException;

public class Day2 {
	
	enum Shape {
		Rock,     // 0
		Paper,    // 1
		Scissors; // 2
		public static final Shape[] values = values();
	}

	static int score(Shape player, Shape opponent) {
		// Subtract the two shapes' values and add 1 (mod 3),
		// so that a player loss is 0, a draw 1, and a win 2
		int result = Math.floorMod(player.ordinal() - opponent.ordinal() + 1, 3);
		// Multiply by 3 to get the outcome score (0,3,6), and add the
		// score for the player's shape (rock 1, paper 2, scissors 3)
		return 3*result + player.ordinal() + 1;
	}

	public static void main (String[] args)
	throws FileNotFoundException {
		// Open file
		File inputFile = new File("input.txt");
		Scanner fileReader = new Scanner(inputFile);

		// Part 1: total score for set of opponent's and player's moves
		// Part 1: total score for set of opponent's moves and outcomes
		HashMap<Character, Shape> oppMoves = new HashMap<Character, Shape>();
		oppMoves.put('A', Shape.Rock);
		oppMoves.put('B', Shape.Paper);
		oppMoves.put('C', Shape.Scissors);
		HashMap<Character, Shape> plyMoves = new HashMap<Character, Shape>();
		plyMoves.put('X', Shape.Rock);
		plyMoves.put('Y', Shape.Paper);
		plyMoves.put('Z', Shape.Scissors);

		int numRounds = 0;
		int totalScore1 = 0;
		int totalScore2 = 0;
		while (fileReader.hasNextLine()) {
			numRounds++;
			String line = fileReader.nextLine();
			Shape oppMove = oppMoves.get(line.charAt(0));
			assert oppMove != null;
			Shape plyMove = plyMoves.get(line.charAt(2));
			assert plyMove != null;
			int roundScore = score(plyMove, oppMove);
			//System.out.println(String.format("%s vs. %s: %d points",
			//                                 plyMove, oppMove,
			//                                 roundScore));
			totalScore1 += roundScore;
			// For Part 2, interpret X,Y,Z as loss, draw or win
			// Get the player shape that gives the desired result
			int shift = plyMove.ordinal() - 1; // -1 loss, 0 draw, 1 win
			plyMove = Shape.values[Math.floorMod(oppMove.ordinal() + shift, 3)];
			roundScore = score(plyMove, oppMove);
			totalScore2 += roundScore;
		}

		System.out.println(String.format("%d rounds played", numRounds));
		System.out.println(String.format("If XYZ is the player's move, the score is %d",
		                                 totalScore1));
		System.out.println(String.format("If XYZ is the round outcome, the score is %d",
		                                 totalScore2));
	}
}

