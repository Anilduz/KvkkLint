<template>
  <section class="newsletter">
    <h2>Bültenimize katılın</h2>
    <form @submit.prevent="subscribe">
      <input v-model="email" type="email" placeholder="E-posta adresiniz" />
      <label>
        <input type="checkbox" v-model="iys" />
        Kampanya ve duyurular için ticari elektronik ileti almak istiyorum.
      </label>
      <router-link to="/kvkk-aydinlatma">Aydınlatma Metni</router-link>
      <button type="submit">Abone ol</button>
    </form>
  </section>
</template>

<script setup lang="ts">
import { ref } from "vue";

const email = ref("");
const iys = ref(false);
function subscribe() {}
</script>
