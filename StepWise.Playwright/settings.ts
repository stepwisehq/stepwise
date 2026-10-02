const originVariable = "STEPWISE_UI_ORIGIN"
const ignoreHttpsErrorsVariable = "STEPWISE_IGNORE_HTTPS_ERRORS"

export const uiOrigin = readOrigin()
export const ignoreHTTPSErrors = readBoolean(ignoreHttpsErrorsVariable)

function readOrigin(): string {
    const value = process.env[originVariable]
    if (!value) {
        throw new Error(`${originVariable} is required. Set it to the public UI origin reported by Aspire, for example https://localhost:5001.`)
    }

    let url: URL
    try {
        url = new URL(value)
    } catch {
        throw new Error(`${originVariable} must be a valid absolute HTTP(S) origin; received ${JSON.stringify(value)}.`)
    }

    const hasOnlyOrigin =
        ["http:", "https:"].includes(url.protocol) &&
    !url.username &&
    !url.password &&
    url.pathname === "/" &&
    !url.search &&
    !url.hash

    if (!hasOnlyOrigin) {
        throw new Error(`${originVariable} must contain only an HTTP(S) origin with no credentials, path, query, or fragment; received ${JSON.stringify(value)}.`)
    }

    return url.origin
}

function readBoolean(name: string): boolean {
    const value = process.env[name]
    if (value === undefined || value === "false") return false
    if (value === "true") return true
    throw new Error(`${name} must be either "true" or "false"; received ${JSON.stringify(value)}.`)
}
