import java.io.File;
import java.util.HashMap;
import java.util.regex.Matcher;
import java.util.regex.Pattern;
import java.util.Scanner;

import java.io.FileNotFoundException;

class DependencyException extends Exception {}

// Abstract classes for invertible arithmetic operations
interface Operation {
	long eval(long lhs, long rhs);
}
class Expression {
	String symbol;
	Operation _eval;
	Operation _getLHS;
	Operation _getRHS;
	public Expression(String symbol, Operation eval,
	                  Operation getLHS, Operation getRHS) {
		this.symbol = symbol;
		this._eval = eval;
		this._getLHS = getLHS;
		this._getRHS = getRHS;
	}
	long eval  (long lhs, long rhs) {return this._eval  .eval(lhs, rhs);}
	long getLHS(long val, long rhs) {return this._getLHS.eval(val, rhs);}
	long getRHS(long val, long lhs) {return this._getRHS.eval(val, lhs);}
}

class Monkey {
	String name;
	boolean isConstant = true;
	int value = 0;
	Expression operation = null;
	String monkey1 = "";
	String monkey2 = "";

	public Monkey(String name) {
		this.name = name;
	}
	long getValue(HashMap<String, Monkey> monkeys, String varMonkey)
	throws DependencyException {
		// Return the calculated value yelled by the monkey
		// If a varMonkey is passed, raise a DependencyException
		// if the monkey depends on its value
		if (this.name.equals(varMonkey)) {
			throw new DependencyException();
		}
		if (this.isConstant) {
			return (long)this.value;
		} else {
			long val1 = monkeys.get(this.monkey1).getValue(monkeys, varMonkey);
			long val2 = monkeys.get(this.monkey2).getValue(monkeys, varMonkey);
			return this.operation.eval(val1, val2);
		}
	}
	long getValue(HashMap<String, Monkey> monkeys)
	throws DependencyException {
		return this.getValue(monkeys, "");
	}
	boolean dependsOn(String name, HashMap<String, Monkey> monkeys) {
		if (this.name.equals(name)) {
			return true;
		}
		if (this.isConstant) {
			return false;
		}
		return monkeys.get(this.monkey1).dependsOn(name, monkeys) ||
		       monkeys.get(this.monkey2).dependsOn(name, monkeys);
	}
	long reverseEngineer(String varMonkey, long targetValue,
	                     HashMap<String, Monkey> monkeys)
	throws DependencyException {
		// Find the value varMonkey needs to yell
		// in order for this monkey to yell targetValue
		if (this.name.equals(varMonkey)) {
			// Variable monkey reached; done
			return targetValue;
		}
		// function can only be called if this depends on varMonkey,
		// so this can't be constant (unless it is itself varMonkey)
		assert !this.isConstant;

		Monkey m1 = monkeys.get(this.monkey1);
		Monkey m2 = monkeys.get(this.monkey2);
		// Evaluate both operand monkeys to find which has a known value
		// (throws uncaught exception if both depend on varMonkey)
		try {
			// assert 1 is known, 2 is variable (else NullPointerExc)
			long m1Value = m1.getValue(monkeys, varMonkey);
			assert m2.dependsOn(varMonkey, monkeys);
			long m2Target = this.operation.getRHS(targetValue, m1Value);
			return m2.reverseEngineer(varMonkey, m2Target, monkeys);
		} catch (DependencyException ex) {
			// 1 must be variable, assert 2 is known (else DependencyExc)
			long m2Value = m2.getValue(monkeys, varMonkey);
			long m1Target = this.operation.getLHS(targetValue, m2Value);
			return m1.reverseEngineer(varMonkey, m1Target, monkeys);
		}
	}
	void print() {
		if (this.isConstant) {
			System.out.println(String.format(
				"%s: %d", this.name, this.value
			));
		} else {
			System.out.println(String.format(
				"%s: %s %s %s", this.name, this.monkey1,
				this.operation.symbol, this.monkey2
			));
		}
	}
}

public class Day21 {

	// Basic operations
	static Operation ADD  = (a, b) -> (a + b);
	static Operation SUB  = (a, b) -> (a - b);
	static Operation SUBR = (a, b) -> (b - a);
	static Operation MUL  = (a, b) -> (a * b);
	static Operation DIV  = (a, b) -> (a / b);
	static Operation DIVR = (a, b) -> (b / a);
	static Operation EQU  = (a, b) -> (a == b ? 1 : 0);
	static Operation SET  = (a, b) -> (b);

	public static void main (String[] args)
	throws FileNotFoundException, DependencyException {
		// Open file
		File inputFile = new File("input.txt");
		Scanner fileReader = new Scanner(inputFile);

		// Expressions (operations + ways to invert them)
		// c = a + b   |  a = c - b  |  b = c - a
		// c = a - b   |  a = c + b  |  b = -(c - a)
		// c = a * b   |  a = c / b  |  b = c / a
		// c = a / b   |  a = c * b  |  b = 1/(c / a)
		// c = a == b  |  a = b      |  b = a  (assuming c is true)
		HashMap<String, Expression> expr = new HashMap<String, Expression>();
		expr.put("+", new Expression("+", ADD, SUB, SUB));
		expr.put("-", new Expression("-", SUB, ADD, SUBR));
		expr.put("*", new Expression("*", MUL, DIV, DIV));
		expr.put("/", new Expression("/", DIV, MUL, DIVR));
		expr.put("=", new Expression("=", EQU, SET, SET));

		// Parse monkeys
		Pattern monkeyPtn = Pattern.compile(
			"(\\w+): (?:(\\d+)|(\\w+) ([\\+\\-\\*\\/]) (\\w+))"
		);
		HashMap<String, Monkey> monkeys = new HashMap<String, Monkey>();
		while (fileReader.hasNextLine()) {
			String line = fileReader.nextLine();
			Matcher m = monkeyPtn.matcher(line);
			if (m.matches()) {
				String name = m.group(1);
				Monkey monkey = new Monkey(name);
				monkeys.put(name, monkey);

				if (m.group(2) != null) {
					// Number literal
					monkey.isConstant = true;
					monkey.value = Integer.parseInt(m.group(2));
				} else {
					// Arithmetic expression
					monkey.isConstant = false;
					monkey.monkey1 = m.group(3);
					monkey.operation = expr.get(m.group(4));
					assert monkey.operation != null;
					monkey.monkey2 = m.group(5);
				}
			} else {
				System.out.println("Monkey match failed: " + line);
			}
		}

		// Part 1: get value of root monkey
		Monkey root = monkeys.get("root");
		long rootVal = root.getValue(monkeys);
		System.out.println("Root monkey yells: " + rootVal);

		// Part 2: find value of humn to satisfy root monkey's equality
		root.operation = expr.get("=");
		long humnVal = root.reverseEngineer("humn", 1, monkeys);
		System.out.println("Human needs to yell: " + humnVal);		
	}
}

