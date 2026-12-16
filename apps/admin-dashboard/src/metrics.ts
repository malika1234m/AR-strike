export type Room = {
  id: string;
  phase: string;
  connected: number;
  capacity: number;
  limit: number;
  seconds: number;
  paused: boolean;
};
export function counts(rooms: Room[]) {
  return {
    active: rooms.filter((r) => r.phase === "IN_PROGRESS").length,
    lobbies: rooms.filter((r) =>
      ["CREATED", "WAITING_FOR_PLAYERS", "READY", "COUNTDOWN"].includes(
        r.phase,
      ),
    ).length,
  };
}

export function trend(values: number[]) {
  const peak = Math.max(1, ...values);
  return values
    .map((value, i) =>
      [
        Math.round((i * 500) / Math.max(1, values.length - 1)),
        Math.round(94 - (90 * value) / peak),
      ].join(","),
    )
    .join(" ");
}
