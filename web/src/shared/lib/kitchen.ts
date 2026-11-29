export type KitchenSceneName = "GRILL" | "COFFEE" | "BAKERY" | "JUICE";

export const KITCHEN_SCENES: readonly KitchenSceneName[] = ["GRILL", "COFFEE", "BAKERY", "JUICE"];

/** Unknown or missing values fall back to the grill, the column's database default. */
export const toKitchenScene = (value: string | null | undefined): KitchenSceneName =>
  KITCHEN_SCENES.find((scene) => scene === value) ?? "GRILL";
