import { GetTokenOptions, TokenCredential } from "@azure/core-auth"

export class CookieTokenProvider implements TokenCredential {
    async getToken(scopes: string | string[], options?: GetTokenOptions) {
        return null
    }
}