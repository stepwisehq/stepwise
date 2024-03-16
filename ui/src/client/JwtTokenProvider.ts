import { GetTokenOptions, TokenCredential } from "@azure/core-auth";

export class JwtTokenProvider implements TokenCredential {
    constructor(readonly token: string) {}

    async getToken(scopes: string | string[], options?: GetTokenOptions) {
        return {
            token: this.token,
            expiresOnTimestamp: Date.now() + 999999999999
        }
    }
}