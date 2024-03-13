import { describe, expect, it } from 'vitest'
import { extendUiSchemaWithSchemaAnnotations } from './util'


describe('extendUiSchema', () => {
    it('Does something', () => {
        var schema = {
            "type": "object",
            "required": [
                "name"
            ],
            "properties": {
                "name": {
                    "type": "string",
                    "title": "Name"
                },
                "comment": {
                    "type": [
                        "string",
                        "null"
                    ],
                    "title": "Description"
                },
                "parameters": {
                    "type": "object",
                    "properties": {
                        "method": {
                            "enum": [
                                "GET",
                                "POST",
                                "PUT",
                                "DELETE",
                                "HEAD",
                                "OPTIONS",
                                "TRACE"
                            ],
                            "title": "Method",
                            "default": "GET"
                        },
                        "url": {
                            "type": "string",
                            "title": "Target URL",
                            "ui:placeholder": "Url"
                        },
                        "captureBody": {
                            "type": "boolean",
                            "title": "Capture Body"
                        },
                        "captureData": {
                            "type": "boolean",
                            "title": "Capture Data"
                        },
                        "headers": {
                            "type": "object",
                            "additionalProperties": {
                                "$ref": "#/$defs/httpHeaderValues"
                            },
                            "title": "Headers"
                        }
                    },
                    "$defs": {
                        "httpHeaderValues": {
                            "type": "array",
                            "items": {
                                "type": "string"
                            },
                            "title": "Values"
                        }
                    },
                    "title": "Parameters"
                }
            },
            "$defs": {
                "httpHeaderValues": {
                    "type": "array",
                    "items": {
                        "type": "string"
                    },
                    "title": "Values"
                }
            }
        }
        console.log(extendUiSchemaWithSchemaAnnotations(schema))
        return expect(true).toBeTruthy()
    })
})