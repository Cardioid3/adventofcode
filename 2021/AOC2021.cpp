#include <iostream>
#include <string>
using namespace std;

void day1(); void day2(); void day3(); void day4(); void day5();
void day6(); void day7(); void day8(); void day9(); void day10();
void day11(); void day12(); void day13(); void day14(); void day15();
void day16(); void day17(); void day18(); void day19(); void day20();
void day21(); void day22(); void day23(); void day24(); void day25();
int main(int argc, char *argv[]) {
	int dayNum;
	if (argc >= 2) {
		dayNum = stoi(argv[1]);
	} else {
		cout << "Day number: ";
		cin >> dayNum;
	}

	switch (dayNum) {
		case 1: day1(); break;
		case 2: day2(); break;
		case 3: day3(); break;
		case 4: day4(); break;
		case 5: day5(); break;
		case 6: day6(); break;
		case 7: day7(); break;
		case 8: day8(); break;
		case 9: day9(); break;
		case 10: day10(); break;
		case 11: day11(); break;
		case 12: day12(); break;
		case 13: day13(); break;
		case 14: day14(); break;
		case 15: day15(); break;
		case 16: day16(); break;
		case 17: day17(); break;
		case 18: day18(); break;
		case 19: day19(); break;
		case 20: day20(); break;
		case 21: day21(); break;
		case 22: day22(); break;
		case 23: day23(); break;
		case 24: day24(); break;
		case 25: day25(); break;
		default: cerr << "Invalid day number"; break;
	}
}
