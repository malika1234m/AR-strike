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
