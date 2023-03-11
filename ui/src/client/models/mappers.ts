import * as coreClient from "@azure/core-client";

export const AuthLoginDto: coreClient.CompositeMapper = {
  type: {
    name: "Composite",
    className: "AuthLoginDto",
    modelProperties: {
      userName: {
        constraints: {
          MinLength: 1
        },
        serializedName: "userName",
        required: true,
        type: {
          name: "String"
        }
      },
      password: {
        constraints: {
          MinLength: 1
        },
        serializedName: "password",
        required: true,
        type: {
          name: "String"
        }
      },
      rememberMe: {
        serializedName: "rememberMe",
        type: {
          name: "Boolean"
        }
      }
    }
  }
};

export const AuthRegisterDto: coreClient.CompositeMapper = {
  type: {
    name: "Composite",
    className: "AuthRegisterDto",
    modelProperties: {
      email: {
        constraints: {
          MinLength: 1
        },
        serializedName: "email",
        required: true,
        type: {
          name: "String"
        }
      },
      password: {
        constraints: {
          MinLength: 1
        },
        serializedName: "password",
        required: true,
        type: {
          name: "String"
        }
      },
      stuff: {
        serializedName: "stuff",
        required: true,
        type: {
          name: "Sequence",
          element: {
            type: {
              name: "Composite",
              className: "Stuff"
            }
          }
        }
      }
    }
  }
};

export const Stuff: coreClient.CompositeMapper = {
  type: {
    name: "Composite",
    className: "Stuff",
    modelProperties: {
      name: {
        constraints: {
          MaxLength: 10,
          MinLength: 5
        },
        serializedName: "name",
        nullable: true,
        type: {
          name: "String"
        }
      }
    }
  }
};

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
      orgId: {
        serializedName: "orgId",
        required: true,
        type: {
          name: "Number"
        }
      },
      workspaceId: {
        serializedName: "workspaceId",
        required: true,
        type: {
          name: "Number"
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

export const WorkspaceDto: coreClient.CompositeMapper = {
  type: {
    name: "Composite",
    className: "WorkspaceDto",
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
      orgId: {
        serializedName: "orgId",
        required: true,
        type: {
          name: "Number"
        }
      }
    }
  }
};

export const WorkspaceCreateDto: coreClient.CompositeMapper = {
  type: {
    name: "Composite",
    className: "WorkspaceCreateDto",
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
