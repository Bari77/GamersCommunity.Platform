/** What a new account must provide. The birth date only serves to check the age. */
export interface TermsAcceptance {
    /** `yyyy-MM-dd`. */
    birthDate: string;
    termsVersion: number;
}
