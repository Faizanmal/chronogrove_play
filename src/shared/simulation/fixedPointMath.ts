export const FIXED_POINT_SCALE = 1000;
export const INT32_MIN = -2147483648;
export const INT32_MAX = 2147483647;
export const UINT32_MAX = 4294967295;

export function isInt32(value: number): boolean {
  return Number.isInteger(value) && value >= INT32_MIN && value <= INT32_MAX;
}

export function isUInt32(value: number): boolean {
  return Number.isInteger(value) && value >= 0 && value <= UINT32_MAX;
}

export function assertInt32(value: number, label = 'value'): number {
  if (!isInt32(value)) {
    throw new RangeError(`Expected int32 for ${label}, received ${String(value)}`);
  }
  return value;
}

export function assertUInt32(value: number, label = 'value'): number {
  if (!isUInt32(value)) {
    throw new RangeError(`Expected uint32 for ${label}, received ${String(value)}`);
  }
  return value;
}

export function addChecked(a: number, b: number): number {
  assertInt32(a, 'a');
  assertInt32(b, 'b');
  const sum = a + b;
  if (sum < INT32_MIN || sum > INT32_MAX) {
    throw new RangeError(`int32 overflow in addChecked(${a}, ${b})`);
  }
  return sum;
}

export function subChecked(a: number, b: number): number {
  assertInt32(a, 'a');
  assertInt32(b, 'b');
  const diff = a - b;
  if (diff < INT32_MIN || diff > INT32_MAX) {
    throw new RangeError(`int32 overflow in subChecked(${a}, ${b})`);
  }
  return diff;
}

export function mulChecked(a: number, b: number): number {
  assertInt32(a, 'a');
  assertInt32(b, 'b');
  const prod = BigInt(a) * BigInt(b);
  if (prod < BigInt(INT32_MIN) || prod > BigInt(INT32_MAX)) {
    throw new RangeError(`int32 overflow in mulChecked(${a}, ${b})`);
  }
  return Number(prod);
}

export function divTrunc(dividend: number, divisor: number): number {
  assertInt32(dividend, 'dividend');
  assertInt32(divisor, 'divisor');
  if (divisor === 0) {
    throw new RangeError('Division by zero in divTrunc');
  }
  if (dividend === INT32_MIN && divisor === -1) {
    throw new RangeError('int32 overflow in divTrunc(INT32_MIN, -1)');
  }
  const q = BigInt(dividend) / BigInt(divisor);
  return Number(q);
}

export function mulDiv(a: number, b: number, divisor: number): number {
  assertInt32(a, 'a');
  assertInt32(b, 'b');
  assertInt32(divisor, 'divisor');
  if (divisor === 0) {
    throw new RangeError('Division by zero in mulDiv');
  }
  const result = (BigInt(a) * BigInt(b)) / BigInt(divisor);
  if (result < BigInt(INT32_MIN) || result > BigInt(INT32_MAX)) {
    throw new RangeError(`int32 overflow in mulDiv(${a}, ${b}, ${divisor})`);
  }
  return Number(result);
}

export function clampInt(value: number, min: number, max: number): number {
  assertInt32(value, 'value');
  assertInt32(min, 'min');
  assertInt32(max, 'max');
  if (min > max) {
    throw new RangeError(`Invalid clamp range [${min}, ${max}]`);
  }
  if (value < min) return min;
  if (value > max) return max;
  return value;
}

export function absInt(value: number): number {
  assertInt32(value, 'value');
  if (value === INT32_MIN) {
    throw new RangeError('int32 overflow in absInt(INT32_MIN)');
  }
  return value < 0 ? -value : value;
}
