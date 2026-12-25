use std::env;
use std::io;

mod day01_dusty_shed;
mod day02_fulminating_farmland;
mod day03_foggy_forest;
mod day04_perilous_pier;
mod day05_rhythmic_factory;
mod day06_obscured_airfield;
//mod day07_lava_flows;
mod day08_word_pass;
//mod day09_peaceful_parlor;
//mod day10_icy_expanse;
//mod day11_sprawling_warehouse;
//mod day12_unfathomable_workshop;

fn main() {
    loop {
        println!("Day number:");
        let mut buffer = String::new();
        io::stdin().read_line(&mut buffer)
            .expect("Failed to read line");

        let day: u32 = match buffer.trim().parse() {
            Ok(num) => num,
            Err(_) => { println!("Error parsing number"); continue; }
        };

        let path = env::current_dir().expect("Error getting cwd");
        let path = path.join("src");

        match day {
            1 => { day01_dusty_shed::run(path.join("day01_dusty_shed")); break; },
            2 => { day02_fulminating_farmland::run(path.join("day02_fulminating_farmland")); break; },
            3 => { day03_foggy_forest::run(path.join("day03_foggy_forest")); break; },
            4 => { day04_perilous_pier::run(path.join("day04_perilous_pier")); break; },
            5 => { day05_rhythmic_factory::run(path.join("day05_rhythmic_factory")); break; },
            6 => { day06_obscured_airfield::run(path.join("day06_obscured_airfield")); break; },
            //7 => { day07_lava_flows::run(path.join("day07_lava_flows")); break; },
            8 => { day08_word_pass::run(path.join("day08_word_pass")); break; },
            //9 => { day09_peaceful_parlor::run(path.join("day09_peaceful_parlor")); break; },
            //10 => { day10_icy_expanse::run(path.join("day10_icy_expanse")); break; },
            //11 => { day11_sprawling_warehouse::run(path.join("day11_sprawling_warehouse")); break; },
            //12 => { day12_unfathomable_workshop::run(path.join("day12_unfathomable_workshop")); break; },
            _ => println!("Invalid day number")
        }
    }
}
