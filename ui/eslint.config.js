import tsParser from '@typescript-eslint/parser'
import tsPlugin from '@typescript-eslint/eslint-plugin'
import sharedRules from '../eslint.rules.mjs'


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
            ["ts/semi"]: sharedRules.semi,
            ["ts/indent"]: sharedRules.indent,
            ["ts/no-unused-vars"]: sharedRules["no-unused-vars"]
        }
    }
];
