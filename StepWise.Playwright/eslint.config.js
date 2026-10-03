import js from "@eslint/js"
import stylistic from "@stylistic/eslint-plugin"
import { defineConfig, globalIgnores } from "eslint/config"
import playwright from "eslint-plugin-playwright"
import tseslint from "typescript-eslint"
import sharedRules from "../eslint.rules.mjs"

export default defineConfig([
    globalIgnores(["playwright-report/**", "test-results/**", "blob-report/**"]),
    js.configs.recommended,
    {
        files: ["**/*.ts"],
        extends: [tseslint.configs.recommendedTypeChecked],
        plugins: {
            "@stylistic": stylistic,
        },
        languageOptions: {
            parserOptions: {
                projectService: true,
                tsconfigRootDir: import.meta.dirname,
            },
        },
        rules: {
            "@stylistic/semi": sharedRules.semi,
            "@stylistic/indent": sharedRules.indent,
            "@typescript-eslint/no-unused-vars": sharedRules["no-unused-vars"],
        },
    },
    {
        files: ["tests/**/*.ts", "schema-form-tests/**/*.ts"],
        extends: [playwright.configs["flat/recommended"]],
    },
])
