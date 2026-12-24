import { TermsAcceptance } from "./terms-acceptance.model";

export interface GoogleSignInExtra extends Partial<TermsAcceptance> {
    password?: string;
}
