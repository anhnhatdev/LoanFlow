export const calculateMaxBorrowingCapacity = (monthlyIncome: number): number => {
  if (monthlyIncome <= 0) return 0;
  return Math.min(monthlyIncome * 12, 2_000_000_000);
};

export const validateLoanRequest = (
  amount: number,
  monthlyIncome: number,
  termMonths: number
): { isValid: boolean; error?: string } => {
  if (amount <= 0) return { isValid: false, error: 'Amount must be greater than zero' };
  if (monthlyIncome < 5_000_000) return { isValid: false, error: 'Minimum income requirement is 5,000,000 VND' };
  if (termMonths < 1 || termMonths > 60) return { isValid: false, error: 'Term must be between 1 and 60 months' };

  const maxCapacity = calculateMaxBorrowingCapacity(monthlyIncome);
  if (amount > maxCapacity) {
    return {
      isValid: false,
      error: `Requested amount exceeds maximum borrowing limit of ${maxCapacity.toLocaleString()} VND`,
    };
  }

  return { isValid: true };
};

export const runLoanCalculatorTests = () => {
  // Test 1: 15M income -> 180M capacity
  const capacity = calculateMaxBorrowingCapacity(15_000_000);
  if (capacity !== 180_000_000) throw new Error('Expected 180M capacity');

  // Test 2: 200M income -> capped at 2B
  const cappedCapacity = calculateMaxBorrowingCapacity(200_000_000);
  if (cappedCapacity !== 2_000_000_000) throw new Error('Expected 2B capped capacity');

  // Test 3: Exceeding capacity fails validation
  const validation = validateLoanRequest(200_000_000, 15_000_000, 24);
  if (validation.isValid) throw new Error('Should have failed limit validation');

  return true;
};
