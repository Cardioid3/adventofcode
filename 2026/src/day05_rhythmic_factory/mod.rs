//use itertools::Itertools;
use regex::Regex;
use std::collections::HashSet;
use std::fs;
use std::path::PathBuf;

type Number = usize;

enum ButtonType {
    Append(Number),
    Multiply(Number),
    Divide(Number),
    Replace(Number, Number),
    Octal,
    Backspace
}

struct StackEntry {
    button_id: usize,
    start_value: Number
}

pub fn run(path: PathBuf) {
	let contents = fs::read_to_string(path.join("input.txt"))
        .expect("Error reading input file");

    // Parse available buttons
    let button_ptn = Regex::new(r"\[(\d*?)([\*\/]?|->|oct|bksp)(\d*)\]").unwrap();
    let buttons: Vec<ButtonType> = button_ptn.captures_iter(&contents)
        .map(parse_button).collect();
    let _button_names: Vec<_> = button_ptn.find_iter(&contents)
        .map(|m| m.as_str()).collect();

    // Part 1: number of possible values after at most 3 presses
    let mut three_button_values: HashSet<Number> = HashSet::from([0]);
    let button_limit = 3;

    // Part 2: number of all possible values with at most 4 digits
    let mut all_values: HashSet<Number> = HashSet::from([0]);
    let value_limit = 9999;

    let mut stack: Vec<StackEntry> = Vec::new();
    let mut current_value = 0;
    let mut next_button_id = 0;
    'main: loop {
        while next_button_id >= buttons.len() {
            // Remove a button from the stack; if none left, we're done
            match stack.pop() {
                None => break 'main,
                Some(prev_entry) => {
                    current_value = prev_entry.start_value;
                    next_button_id = prev_entry.button_id + 1;
                }
            }
        }

        // Try the next button
        let button = &buttons[next_button_id];
        let next_value = press_button(current_value, button);

        // Skip this button if the value is too big or we have the value
        // on the current stack already
        // Only check against the hashset of previous values if we're over
        // the button limit, otherwise we may miss new values that need
        // shorter paths to the same values for Part 1
        let num_buttons = stack.len() + 1;
        if next_value > value_limit
            || next_value == current_value
            || num_buttons > button_limit && all_values.contains(&next_value)
            || stack.iter().any(|s| s.start_value == next_value) {
            next_button_id += 1;
            continue;
        }
        if num_buttons <= button_limit {
            three_button_values.insert(next_value);
        }
        all_values.insert(next_value);

        // Print button sequence and value (uncomment itertools import)
        // let buttons_str = stack.iter()
        //     .map(|s| _button_names[s.button_index])
        //     .join(" ") + " " + _button_names[next_button_index];
        // println!("{buttons_str} => {next_value}");

        // Put it on the stack & go deeper
        stack.push(StackEntry {
            button_id: next_button_id,
            start_value: current_value
        });
        current_value = next_value;
        next_button_id = 0;
    }

    let three_button_sum: Number = three_button_values.iter().sum();
    let four_digit_sum: Number = all_values.iter().sum();
    //println!("Possible values: {three_button_values:?}");
    println!("Sum of possible values with three button presses: {three_button_sum}");
    println!("Sum of all possible four-digit values: {four_digit_sum}");
}

fn parse_button(m: regex::Captures) -> ButtonType {
    let (_, [a, op, b]) = m.extract();
    let a = a.parse::<Number>();
    let b = b.parse::<Number>();
    return match op {
        "" => ButtonType::Append(
            validate_digit(b.expect("no operand for append"))),
        "*" => ButtonType::Multiply(
            b.expect("no operand for multiply")),
        "/" => ButtonType::Divide(
            b.expect("no operand for divide")),
        "->" => ButtonType::Replace(
            validate_digit(a.expect("no operand 1 for replace")),
            validate_digit(b.expect("no operand 2 for replace"))),
        "oct" => ButtonType::Octal,
        "bksp" => ButtonType::Backspace,
        _ => panic!("unknown operand")
    };
}

fn validate_digit(x: Number) -> Number {
    if /*x < 0 ||*/ x > 9 {
        panic!("invalid digit {x} for button type");
    }
    return x;
}

fn press_button(n: Number, button: &ButtonType) -> Number {
    return match button {
        ButtonType::Append(x)
            => 10 * n + x,
        ButtonType::Multiply(x)
            => n * x,
        ButtonType::Divide(x)
            => n / x,
        ButtonType::Replace(a, b)
            => replace_digit(n, *a, *b),
        ButtonType::Octal
            => to_octal(n),
        ButtonType::Backspace
            => n / 10
    }
}

fn to_octal(mut n: Number) -> Number {
    let mut res = 0;
    let mut place = 1;
    while n > 0 {
        res += place * (n % 8);
        n /= 8;
        place *= 10;
    }
    return res;
}

fn replace_digit(mut n: Number, a: Number, b: Number) -> Number {
    if n == 0 && a == 0 {
        return b;
    }
    let mut res = 0;
    let mut place = 1;
    while n > 0 {
        let mut digit = n % 10;
        if digit == a {
            digit = b;
        }
        res += place * digit;
        n /= 10;
        place *= 10;
    }
    return res;
}