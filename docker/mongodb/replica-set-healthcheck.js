const replicaSetName = "rs0";
const replicaSetConfiguration = {
  _id: replicaSetName,
  members: [{ _id: 0, host: "mongodb:27017" }]
};

function fail(message) {
  print(message);
  quit(1);
}

function isNotInitialized(error) {
  return error?.code === 94 || error?.codeName === "NotYetInitialized";
}

function initializeReplicaSet() {
  try {
    const result = rs.initiate(replicaSetConfiguration);
    if (result?.ok === 1) {
      print("Replica set initialization requested; waiting for PRIMARY.");
      quit(1);
    }

    fail("Replica set initialization did not succeed.");
  } catch (error) {
    if (error?.code === 23 || error?.codeName === "AlreadyInitialized") {
      fail("Replica set initialization is already in progress; retrying readiness check.");
    }

    fail("Replica set initialization failed.");
  }
}

let status;
try {
  status = rs.status();
} catch (error) {
  if (isNotInitialized(error)) {
    initializeReplicaSet();
  }

  fail("MongoDB replica set status is unavailable.");
}

if (status?.code === 94 || status?.codeName === "NotYetInitialized") {
  initializeReplicaSet();
}

if (status?.set !== replicaSetName) {
  fail("MongoDB replica set name does not match the configured name.");
}

if (status?.myState !== 1) {
  fail("MongoDB replica set member is not PRIMARY yet.");
}

print("MongoDB replica set rs0 is PRIMARY.");
quit(0);
