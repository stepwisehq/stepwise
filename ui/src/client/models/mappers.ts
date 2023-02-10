import * as coreClient from "@azure/core-client";

export const RunbookDto: coreClient.CompositeMapper = {
  type: {
    name: "Composite",
    className: "RunbookDto",
    modelProperties: {
      id: {
        serializedName: "id",
        required: true,
        type: {
          name: "Number"
        }
      },
      name: {
        constraints: {
          MinLength: 1
        },
        serializedName: "name",
        required: true,
        type: {
          name: "String"
        }
      },
      docId: {
        serializedName: "docId",
        required: true,
        type: {
          name: "Number"
        }
      }
    }
  }
};

export const RunbookCreateDto: coreClient.CompositeMapper = {
  type: {
    name: "Composite",
    className: "RunbookCreateDto",
    modelProperties: {
      name: {
        constraints: {
          MinLength: 1
        },
        serializedName: "name",
        required: true,
        type: {
          name: "String"
        }
      }
    }
  }
};
