// expect: ddd/allowed-layer-subfolders
// utils/ is not one of domain/'s folders (contracts, interfaces, errors, model, events, constants).
export const slug = (value: string): string => value.toLowerCase();
