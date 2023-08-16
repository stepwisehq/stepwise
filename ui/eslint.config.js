import tsParser from '@typescript-eslint/parser'
import tsPlugin from '@typescript-eslint/eslint-plugin'


export default [
    {
        files: ['src/**/*.ts', 'src/**/*.tsx', 'src/**/*.mts', 'src/**/*.cts'],
        ignores: ["src/client/**/*"],
        plugins: {
            ts: tsPlugin,
        },
        languageOptions: {
            parser: tsParser,
        },
        rules: {
            ["ts/semi"]: ["error", "never"],
            ["ts/indent"]: ["error", 4, { ignoredNodes: ["ConditionalExpression", "JSXElement"] }],
            ["ts/no-unused-vars"]: ["error"]
        }
    }
];