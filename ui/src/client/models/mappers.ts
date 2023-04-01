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

export const UserDto: coreClient.CompositeMapper = {
  type: {
    name: "Composite",
    className: "UserDto",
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

export const FileInfoDto: coreClient.CompositeMapper = {
  type: {
    name: "Composite",
    className: "FileInfoDto",
    modelProperties: {
      id: {
        serializedName: "id",
        required: true,
        type: {
          name: "Uuid"
        }
      },
      mediaType: {
        constraints: {
          MinLength: 1
        },
        serializedName: "mediaType",
        required: true,
        type: {
          name: "String"
        }
      },
      fileName: {
        serializedName: "fileName",
        nullable: true,
        type: {
          name: "String"
        }
      },
      url: {
        constraints: {
          MinLength: 1
        },
        serializedName: "url",
        required: true,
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

export const FileCreateDto: coreClient.CompositeMapper = {
  type: {
    name: "Composite",
    className: "FileCreateDto",
    modelProperties: {
      org: {
        serializedName: "org",
        required: true,
        type: {
          name: "Number"
        }
      },
      length: {
        serializedName: "length",
        required: true,
        type: {
          name: "Number"
        }
      },
      mediaType: {
        constraints: {
          MinLength: 1
        },
        serializedName: "mediaType",
        required: true,
        type: {
          name: "String"
        }
      },
      fileName: {
        constraints: {
          MinLength: 1
        },
        serializedName: "fileName",
        required: true,
        type: {
          name: "String"
        }
      }
    }
  }
};
