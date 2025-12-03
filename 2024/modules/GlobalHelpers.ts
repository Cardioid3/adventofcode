export function *indexOfAll(str: string, query: string) {
    let offset = 0;
    while (true) {
        let index = str.indexOf(query);
        if (index < 0) {
            return;
        }
        yield offset + index;
        str = str.substring(index + 1);
        offset += index + 1;
    }
}

export function popMin<T>(arr: T[], selector: (T) => number): T {
    // Remove and return minimum value by key
    let i = 0;
    let minIndex = -1;
    let minItem: T = null;
    let minValue = Number.MAX_VALUE;
    for (const item of arr) {
        const value = selector(item);
        if (value < minValue) {
            minIndex = i;
            minItem = item;
            minValue = value;
        }
        i++;
    }
    if (minIndex >= 0) {
        arr.splice(minIndex, 1);
    }
    return minItem;
}

export class Counter<T> extends Map<T, number> {
    get(key: T): number {
        return super.get(key) ?? 0;
    }

    add(key: T, value: number = 1) {
        this.set(key, this.get(key) + value);
    }

    total(): number {
        let t = 0;
        for (const v of this.values()) {
            t += v;
        }
        return t;
    }
}

export class ArrayMap<TKey, TVal> extends Map<TKey, TVal[]> {
    get(key: TKey): TVal[] {
        return super.get(key) ?? [];
    }

    add(key: TKey, val: TVal) {
        const arr = super.get(key);
        if (arr !== undefined) {
            arr.push(val);
        } else {
            this.set(key, [val]);
        }
    }
}

