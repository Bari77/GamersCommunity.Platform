/** Today in the visitor's time zone, as `yyyy-MM-dd`. */
export function todayIso(now = new Date()): string {
    const month = String(now.getMonth() + 1).padStart(2, "0");
    const day = String(now.getDate()).padStart(2, "0");
    return `${now.getFullYear()}-${month}-${day}`;
}

/** Whether someone born on `birthDate` (`yyyy-MM-dd`) has reached an age. The server decides, this only answers sooner. */
export function hasReachedAge(birthDate: string, age: number, now = new Date()): boolean {
    const [year, ...rest] = birthDate.split("-");
    return [String(Number(year) + age).padStart(4, "0"), ...rest].join("-") <= todayIso(now);
}
