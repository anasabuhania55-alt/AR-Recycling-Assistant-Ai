from flask import Flask, request, jsonify
from tensorflow.keras.models import load_model
from PIL import Image
import numpy as np
import io

app = Flask(__name__)

model = load_model("keras_model.h5", compile=False)

with open("labels.txt", "r") as f:
    labels = [line.strip() for line in f.readlines()]

@app.route("/predict", methods=["POST"])
def predict():
    file = request.files["image"]

    image = Image.open(io.BytesIO(file.read())).convert("RGB")
    image = image.resize((224, 224))

    img = np.asarray(image).astype(np.float32)

    img = (img / 127.5) - 1

    img = np.expand_dims(img, axis=0)

    prediction = model.predict(img)

    best_index = np.argmax(prediction)

    label = labels[best_index]

    confidence = float(prediction[0][best_index]) * 100

    return jsonify({
        "label": label,
        "confidence": confidence
    })

if __name__ == "__main__":
    app.run(host="0.0.0.0", port=5000)