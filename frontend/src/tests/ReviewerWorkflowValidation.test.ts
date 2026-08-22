export const checkConflictOfInterest = (reviewerId?: string, approverId?: string): boolean => {
  if (!reviewerId || !approverId) return false;
  return reviewerId === approverId;
};

export const validateReviewerProposal = (
  _type: 'requestDocs' | 'proposeApprove' | 'proposeReject',
  remarks: string
): { isValid: boolean; error?: string } => {
  if (!remarks || !remarks.trim()) {
    return {
      isValid: false,
      error: 'Remarks are mandatory when submitting a reviewer recommendation or document request',
    };
  }
  return { isValid: true };
};

export const validateApproverDecision = (
  action: 'approve' | 'reject' | 'disburse',
  rejectionReason?: string
): { isValid: boolean; error?: string } => {
  if (action === 'reject' && (!rejectionReason || !rejectionReason.trim())) {
    return {
      isValid: false,
      error: 'A formal rejection reason is mandatory when executing a loan rejection',
    };
  }
  return { isValid: true };
};

export const runWorkflowValidationTests = () => {
  // Test 1: Conflict detection
  const hasConflict = checkConflictOfInterest('user-123', 'user-123');
  if (!hasConflict) throw new Error('Expected conflict of interest detection');

  const noConflict = checkConflictOfInterest('user-123', 'user-456');
  if (noConflict) throw new Error('Expected no conflict for different users');

  // Test 2: Reviewer remarks validation
  const emptyRemarks = validateReviewerProposal('requestDocs', '  ');
  if (emptyRemarks.isValid) throw new Error('Should have failed on empty remarks');

  // Test 3: Approver rejection reason validation
  const emptyRejection = validateApproverDecision('reject', '');
  if (emptyRejection.isValid) throw new Error('Should have failed on empty rejection reason');

  return true;
};
