use itertools::Itertools;
use std::cmp;
use std::fs;
use std::iter;
use std::path::PathBuf;

pub fn run(path: PathBuf) {
    let contents = fs::read_to_string(path.join("input.txt"))
        .expect("Error reading input file");

    // Part 1: sum of lowest instruction cost (smallest repeating pattern) for each barcode
    let mut total_cost = 0;
    for line in contents.lines() {
        total_cost += get_instruction_count(line);
    }
    println!("Total instruction cost for each barcode: {total_cost}");

    // Part 2: instruction cost for entire file
    let barcode = contents.replace('\n', "");
    total_cost = get_instruction_count(&barcode);
    println!("Overall instruction cost: {total_cost}");
}

const UNKNOWN: char = '?';

fn get_instruction_count(barcode: &str) -> usize {
        // List known colours with their indices
        let known_colours: Vec<_> = barcode.chars().enumerate()
            .filter(|(_, c)| *c != UNKNOWN).collect();
        // Patterns can't be smaller than the number of distinct known colours (all ?s = 1)
        let num_distinct_colours = cmp::max(
            known_colours.iter().map(|(_, c)| c).unique().count(), 1);

        for ptn_size in num_distinct_colours..barcode.len() {
            // Instruction pattern of this size is possible if no two colours
            // in the barcode are different but have the same index mod the size
            let mut ptn: Vec<_> = iter::repeat(UNKNOWN).take(ptn_size).collect();
            let mut contradiction = false;
            for (i, colour) in &known_colours {
                let ptn_value = ptn[i % ptn_size];
                if ptn_value == *colour {
                    continue;
                }
                if ptn_value != UNKNOWN {
                    contradiction = true;
                    break;
                }
                ptn[i % ptn_size] = *colour;
            }
            if !contradiction {
                return ptn_size;
            }
        }
        return barcode.len();
}
