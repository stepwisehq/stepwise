import * as coreClient from "@azure/core-client";

export const Runbook: coreClient.CompositeMapper = {
  type: {
    name: "Composite",
    className: "Runbook",
    modelProperties: {
      runbookId: {
        serializedName: "runbookId",
        type: {
          name: "Number"
        }
      },
      name: {
        serializedName: "name",
        nullable: true,
        type: {
          name: "String"
        }
      }
    }
  }
};
