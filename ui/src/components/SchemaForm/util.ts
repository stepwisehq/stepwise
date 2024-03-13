import { cloneDeep } from "lodash-es"

const handleObject = (node: any, path: any, cUiNode: any) =>
    Object.fromEntries(Object.entries(node.properties).map(([prop, subschema]: any) => {
        const fullCPath = [...path, prop]
        return [prop, handleLayer(subschema, fullCPath, cUiNode[prop] ??= {})]
    }))

const handleArray = (node: any, path: any, cUiNode: any) => handleLayer(node.items, [...path, "items", cUiNode.items ??= {}])

const handleOneOfAnyOf = (node: any, path: any, cUiNode: any, oneOf = node.oneOf) => {
    oneOf.map((n: any) => handleLayer(n, path, cUiNode)).forEach((o: any) => Object.entries(o).forEach(([prop, subschema]) => cUiNode[prop] ??= subschema))
    return cUiNode
}

const handleLayer = (node: any, path: any, cUiNode?: any): any => {
    cUiNode ??= {}
    Object.entries(node).forEach(([key, pVal]) => {
        if (key.startsWith("ui:")) cUiNode[key] ??= pVal // Conflict Resolution: Keep UiSchema
    })
    console.log("Object", node, path, cUiNode)
    if (node.type === "object" && !node.additionalProperties) return handleObject(node, path, cUiNode)
    else if (node.type === "array") return handleArray(node, path, cUiNode)
    else if (node.oneOf) return handleOneOfAnyOf(node, path, cUiNode, node.oneOf)
    else if (node.anyOf) return handleOneOfAnyOf(node, path, cUiNode, node.anyOf)
    // Any other type should not recurse
    return cUiNode
}

export const extendUiSchemaWithSchemaAnnotations = (schema: any, uiSchema = {}) => {
    return handleLayer(cloneDeep(schema), [], cloneDeep(uiSchema))
}