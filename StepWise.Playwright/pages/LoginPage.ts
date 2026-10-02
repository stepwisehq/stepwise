import type { Locator, Page } from "@playwright/test"
import type { PersonaName } from "../api"

export class LoginPage {
    readonly heading: Locator

    constructor(private readonly page: Page) {
        this.heading = page.getByRole("heading", { name: "Login" })
    }

    async goto(): Promise<void> {
        await this.page.goto("/auth/login")
    }

    persona(personaName: PersonaName): Locator {
        return this.page.getByRole("radio", { name: new RegExp(`^${personaName}`) })
    }

    async signInAs(personaName: PersonaName): Promise<void> {
        await this.persona(personaName).check()
        await this.page.getByRole("button", { name: `Sign in as ${personaName}` }).click()
    }
}
